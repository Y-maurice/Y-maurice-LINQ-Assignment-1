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


//foreach (var s in inactiveStudentsQuery)
//{
//    Console.WriteLine(s);
//}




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



