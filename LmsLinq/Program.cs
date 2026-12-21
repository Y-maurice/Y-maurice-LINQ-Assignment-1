using LmsLinq.Data;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);




// Q01
var today = new DateTime(2026, 3, 15);

var inactiveStudentsMethod = db.StudentList
    .Where(student => student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc is null
            || today - student.User.LastLoginAtUtc.Value >= TimeSpan.FromDays(30)))
    .OrderBy(student => student.User.LastLoginAtUtc)
    .Select(student => new
    {
        student.StudentNumber,
        FullName = $"{student.User.FirstName} {student.User.LastName}",
        LastLogin = student.User.LastLoginAtUtc
    });



var inactiveStudentsQuery =
    from student in db.StudentList
    where student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc is null
            || today - student.User.LastLoginAtUtc.Value >= TimeSpan.FromDays(30))
    orderby student.User.LastLoginAtUtc
    select new
    {
        student.StudentNumber,
        FullName = $"{student.User.FirstName} {student.User.LastName}",
        LastLogin = student.User.LastLoginAtUtc
    };


foreach (var s in inactiveStudentsQuery)
{
    Console.WriteLine(s);
}




// Q02 - method syntax
var firstModuleMethod = db.CourseList
    .Where(course => course.Code == "CS101")
    .SelectMany(course => course.Modules)
    .Where(module => module.SortOrder == 1)
    .SelectMany(module => module.Lessons)
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new
    {
        lesson.Title,
        Minutes = lesson.EstimatedMinutes ?? 0
    })
    .ToList();

var totalMinutesMethod = firstModuleMethod.Sum(lesson => lesson.Minutes);

// Q02 - query syntax
var firstModuleQuery =
    (from course in db.CourseList
     where course.Code == "CS101"
     from module in course.Modules
     where module.SortOrder == 1
     from lesson in module.Lessons
     orderby lesson.SortOrder
     select new
     {
         lesson.Title,
         Minutes = lesson.EstimatedMinutes ?? 0
     }).ToList();

var totalMinutesQuery = firstModuleQuery.Sum(lesson => lesson.Minutes);







// Q03
var emptySections = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING"
                      && !section.Enrollments.Any())
    .Select(section => new
    {
        section.SectionCode,
        CourseTitle = section.Course.Title,
        section.Capacity
    });

foreach (var emptySection in emptySections)
{
    Console.WriteLine($"{emptySection.SectionCode} {emptySection.CourseTitle} (capacity {emptySection.Capacity})");
}


// Q04
var mostSeniorInstructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5)
    .Select(instructor => new
    {
        instructor.HireDate,
        FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
        instructor.AcademicTitle
    });

foreach (var instructor in mostSeniorInstructors)
{
    Console.WriteLine($"{instructor.HireDate:yyyy-MM-dd} {instructor.FullName}, {instructor.AcademicTitle}");
}



// Q05
var myWeek = db.EnrollmentList
    .Where(enrollment => enrollment.Student.StudentNumber == "S202500108"
                         && enrollment.Section.Term.TermCode == "2026-SPRING"
                         && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .SelectMany(
        enrollment => enrollment.Section.MeetingSlots,
        (enrollment, slot) => new
        {
            slot.DayCode,
            slot.StartTime,
            slot.EndTime,
            CourseCode = enrollment.Section.Course.Code,
            CourseTitle = enrollment.Section.Course.Title,
            Room = enrollment.Section.Location
        })
    .OrderBy(entry => "SMTWRF".IndexOf(entry.DayCode))
    .ThenBy(entry => entry.StartTime);

foreach (var entry in myWeek)
{
    Console.WriteLine($"{entry.DayCode} {entry.StartTime:HH:mm}-{entry.EndTime:HH:mm} {entry.CourseCode} {entry.CourseTitle} @ {entry.Room}");
}


var todayDate = DateOnly.FromDateTime(today);

// Q06 
var instructorDashboard = db.SectionInstructorList
    .Where(assignment => assignment.Instructor.EmployeeNumber == "EMP-2015-1000"
                         && assignment.Section.Term.StartDate <= todayDate
                         && todayDate <= assignment.Section.Term.EndDate)
    .Select(assignment => assignment.Section)
    .Select(section => new
    {
        section.SectionCode,
        section.Capacity,
        Enrolled = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1),
        Waitlist = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 4)
    })
    .Select(row => new
    {
        row.SectionCode,
        row.Enrolled,
        row.Capacity,
        row.Waitlist,
        FillRatio = (double)row.Enrolled / row.Capacity
    })
    .OrderByDescending(row => row.FillRatio);

foreach (var dashboardRow in instructorDashboard)
{
    var fillPercent = (int)Math.Round(dashboardRow.FillRatio * 100, MidpointRounding.AwayFromZero);
    Console.WriteLine($"{dashboardRow.SectionCode} {dashboardRow.Enrolled}/{dashboardRow.Capacity} ({fillPercent}%) waitlist {dashboardRow.Waitlist}");
}

// Q07 
var collectedPerMethod = db.PaymentMethodList
    .Select(method => new
    {
        method.Name,
        Total = method.Payments.Sum(payment => payment.Amount),
        Largest = method.Payments.Select(payment => payment.Amount).DefaultIfEmpty(0).Max()
    })
    .OrderByDescending(method => method.Total);

foreach (var methodRow in collectedPerMethod)
    Console.WriteLine($"{methodRow.Name} {methodRow.Total:N0} EGP largest {methodRow.Largest:N0}");

// Q08 
var freeInstructors = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments
        .Any(assignment => assignment.Section.Term.TermCode == "2026-SPRING"))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department.Code,
        FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
        instructor.AcademicTitle
    });

foreach (var freeInstructor in freeInstructors)
    Console.WriteLine($"{freeInstructor.DepartmentCode} {freeInstructor.FullName} ({freeInstructor.AcademicTitle})");

// Q09 
var searchText = "data";
var searchResults = db.CourseList
    .Where(course => course.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase))
    .Select(course => new { Kind = "Course", Label = $"{course.Code} {course.Title}" })
    .Concat(db.ProgramList
        .Where(program => program.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
        .Select(program => new { Kind = "Program", Label = $"{program.Code} {program.Name}" }))
    .Concat(db.DepartmentList
        .Where(department => department.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
        .Select(department => new { Kind = "Department", Label = $"{department.Code} {department.Name}" }))
    .ToList();

var coursesTab = searchResults.Where(result => result.Kind == "Course");

Console.WriteLine($"{searchResults.Count} results; Courses tab:");
foreach (var courseResult in coursesTab)
    Console.WriteLine(courseResult.Label);

// Q10 
var promotions = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING"
                      && section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1) < section.Capacity)
    .Select(section => new
    {
        section.SectionCode,
        Next = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatusId == 4 && enrollment.WaitlistPosition != null)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .FirstOrDefault()
    })
    .Where(row => row.Next != null);

foreach (var promotion in promotions)
    Console.WriteLine($"{promotion.SectionCode}: promote {promotion.Next!.Student.StudentNumber} (waitlist #{promotion.Next.WaitlistPosition})");

// Q11
var pageNumber = 2;
var pageSize = 10;
var rosterPage = db.EnrollmentList
    .Where(enrollment => enrollment.Section.SectionCode == "CS101-T6-S1"
                         && enrollment.EnrollmentStatusId == 1)
    .Select(enrollment => enrollment.Student.User)
    .OrderBy(user => user.LastName)
    .ThenBy(user => user.FirstName)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .Select(user => $"{user.LastName}, {user.FirstName}");

Console.WriteLine(string.Join(" | ", rosterPage));

// Q12
var invoiceView = db.InvoiceList
    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .Select(invoice => new
    {
        Lines = invoice.Items.Select(item => $"{item.Description} {item.LineAmount}").ToList(),
        invoice.TotalAmount,
        Paid = invoice.Payments.Sum(payment => payment.Amount)
    })
    .Single();

foreach (var invoiceLine in invoiceView.Lines)
    Console.WriteLine(invoiceLine);
Console.WriteLine($"Total {invoiceView.TotalAmount} Paid {invoiceView.Paid} Remaining {invoiceView.TotalAmount - invoiceView.Paid}");

// Q13
var emailBatches = db.InvoiceList
    .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .Chunk(100);

foreach (var emailBatch in emailBatches)
    Console.WriteLine($"batch of {emailBatch.Length}: {emailBatch.First()} .. {emailBatch.Last()}");

// Q14
var advisedStudent = db.StudentList.Single(student => student.StudentNumber == "S202400059");
var advisedProgram = advisedStudent.Memberships
    .Where(membership => membership.IsActive && !membership.IsDeleted)
    .Select(membership => membership.Program)
    .First();

var passedEnrollments = advisedStudent.Enrollments
    .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
    .ToList();

var nextCourses = advisedProgram.ProgramCourses
    .Select(programCourse => programCourse.Course)
    .Where(course => course.IsActive
        && !passedEnrollments.Any(enrollment => enrollment.Section.CourseId == course.Id)
        && course.Prerequisites.All(prerequisite => passedEnrollments.Any(enrollment =>
            enrollment.Section.CourseId == prerequisite.PrerequisiteCourseId
            && enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
    .OrderBy(course => course.Code)
    .Select(course => course.Code);

var passedCourseCount = passedEnrollments.Select(enrollment => enrollment.Section.CourseId).Distinct().Count();
Console.WriteLine($"{advisedProgram.Code}, passed {passedCourseCount} courses");
Console.WriteLine(string.Join(", ", nextCourses));

// Q15 
var probationAbsences = db.StudentList
    .Where(student => student.CurrentGpa < 2.0m)
    .SelectMany(
        student => student.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatusId == 1
                                 && enrollment.Section.Term.TermCode == "2026-SPRING"
                                 && enrollment.AttendanceRecords.Any(record => record.AttendanceStatusId == 2))
            .Select(enrollment => enrollment.Section.Course.Code)
            .Distinct(),
        (student, courseCode) => new { student.StudentNumber, student.CurrentGpa, CourseCode = courseCode });

foreach (var probationRow in probationAbsences)
    Console.WriteLine($"{probationRow.StudentNumber} {probationRow.CurrentGpa:0.00} {probationRow.CourseCode}");

// Q16 
var perfectAttendance = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.AttendanceRecords.Count > 0
        && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
        && enrollment.AttendanceRecords.All(record => record.AttendanceStatus.CountsAsPresent
                                                      && record.MinutesLate == 0))
    .Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        CourseCode = enrollment.Section.Course.Code,
        Sessions = enrollment.AttendanceRecords.Count
    });

foreach (var perfectRow in perfectAttendance)
    Console.WriteLine($"{perfectRow.StudentNumber} {perfectRow.CourseCode} ({perfectRow.Sessions} sessions)");

// Q17
var atRiskStudents = db.StudentList
    .Where(student => student.CurrentGpa < 2.0m
        && student.Enrollments.Any(enrollment => enrollment.EnrollmentStatusId == 1
                                                 && enrollment.Section.Term.TermCode == "2026-SPRING")
        && student.Invoices.Any(invoice => invoice.TotalAmount > invoice.PaidAmount))
    .Select(student => new
    {
        student.StudentNumber,
        student.CurrentGpa,
        Debt = student.Invoices.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
    })
    .OrderBy(risk => risk.CurrentGpa)
    .ThenByDescending(risk => risk.Debt);

foreach (var risk in atRiskStudents)
    Console.WriteLine($"{risk.StudentNumber} GPA {risk.CurrentGpa:0.00} owes {risk.Debt}");

// Q18 
var hardestCourses = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
                         && enrollment.FinalScore != null)
    .GroupBy(enrollment => enrollment.Section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        Average = courseGroup.Average(enrollment => enrollment.FinalScore!.Value),
        Lowest = courseGroup.Min(enrollment => enrollment.FinalScore!.Value),
        Highest = courseGroup.Max(enrollment => enrollment.FinalScore!.Value)
    })
    .OrderBy(course => course.Average)
    .Take(5);

foreach (var hardCourse in hardestCourses)
    Console.WriteLine($"{hardCourse.CourseCode} avg {hardCourse.Average:0.00} min {hardCourse.Lowest} max {hardCourse.Highest}");

// Q19 
var transcriptRows = db.EnrollmentList
    .Where(enrollment => enrollment.Student.StudentNumber == "S202300178"
                         && enrollment.FinalGrade != null)
    .OrderBy(enrollment => enrollment.Section.TermId)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        TermCode = enrollment.Section.Term.TermCode,
        CourseCode = enrollment.Section.Course.Code,
        Grade = enrollment.FinalGrade!,
        Credits = enrollment.Section.Course.CreditHours
    })
    .ToList();

var creditsEarned = transcriptRows
    .Where(transcriptRow => transcriptRow.Grade != "F")
    .Select(transcriptRow => new { transcriptRow.CourseCode, transcriptRow.Credits })
    .Distinct()
    .Sum(passedCourse => passedCourse.Credits);

var lastTermStudied = transcriptRows
    .Select(transcriptRow => transcriptRow.TermCode)
    .LastOrDefault() ?? "none";

foreach (var transcriptRow in transcriptRows)
    Console.WriteLine($"{transcriptRow.TermCode} {transcriptRow.CourseCode} {transcriptRow.Grade} {transcriptRow.Credits}h");
Console.WriteLine($"Credits earned: {creditsEarned}h | Last term studied: {lastTermStudied}");

// Q20
var coursesNeedingSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course.Code)
    .Where(courseSections =>
        courseSections.All(section => section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == 1)
                                      >= section.Capacity * 0.8)
        && courseSections.Any(section => section.Enrollments.Any(enrollment => enrollment.EnrollmentStatusId == 4)))
    .Select(courseSections => new { CourseCode = courseSections.Key, Sections = courseSections.Count() });

foreach (var neededCourse in coursesNeedingSection)
    Console.WriteLine($"{neededCourse.CourseCode}: {neededCourse.Sections} sections");

