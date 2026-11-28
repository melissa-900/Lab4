using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class ServiceProperties
    {
        // P5 · Оракул
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void P5_Oracle_service_enroll_matches_direct_course_enroll(
            Course course, Student[] students)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);
            service.CreateCourse(course.Id, course.Capacity);

            var directCourse = Copy(course);

            foreach (var student in students)
            {
                var serviceResult = service.Enroll(course.Id, student);
                var directResult = directCourse.Enroll(student);
                serviceResult.Should().Be(directResult);
            }

            var savedCourse = repo.Get(course.Id);
            savedCourse.Students.Count.Should().Be(directCourse.Students.Count);
            savedCourse.FreeSeats.Should().Be(directCourse.FreeSeats);
            savedCourse.IsFull.Should().Be(directCourse.IsFull);
        }

        // P6 · Метаморфічна
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property P6_Metamorphic_enrolling_in_extra_course_increases_student_courses_by_one(
            Course c1, Course c2, Student student)
        {
            bool distinctCourses = c1.Id != c2.Id;
            bool ok = true;

            if (distinctCourses)
            {
                var repo = new EnrollmentRepository();
                var service = new EnrollmentService(repo);
                service.CreateCourse(c1.Id, c1.Capacity);
                service.CreateCourse(c2.Id, c2.Capacity);

                service.Enroll(c1.Id, student);
                var coursesAfterOne = service.CoursesOf(student.Id);
                var totalAfterOne = service.TotalEnrollments();

                service.Enroll(c2.Id, student);
                var coursesAfterTwo = service.CoursesOf(student.Id);
                var totalAfterTwo = service.TotalEnrollments();

                ok = coursesAfterTwo == coursesAfterOne + 1
                  && totalAfterTwo == totalAfterOne + 1;
            }

            return ok.When(distinctCourses);
        }

        // P7 · Легко перевірити
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void P7_EasyToVerify_total_enrollments_equals_successful_enrolls(
            Course course, Student[] students)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);
            service.CreateCourse(course.Id, course.Capacity);

            int successfulEnrolls = 0;
            foreach (var student in students)
            {
                if (service.Enroll(course.Id, student))
                    successfulEnrolls++;
            }

            service.TotalEnrollments().Should().Be(successfulEnrolls);
        }

        // Виняток · EnrollmentService.CreateCourse
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void CreateCourse_duplicate_id_throws_invalid_operation(
            Course course, PositiveInt secondCapacity)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);
            service.CreateCourse(course.Id, course.Capacity);

            Action act = () => service.CreateCourse(course.Id, secondCapacity.Get);
            act.Should().Throw<InvalidOperationException>();
        }

        // Виняток · EnrollmentService.Enroll
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Enroll_nonexistent_course_throws_key_not_found(
            Course course, Student student)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);

            Action act = () => service.Enroll(course.Id, student);
            act.Should().Throw<KeyNotFoundException>();
        }

        private static Course Copy(Course source)
        {
            var copy = new Course(source.Id, source.Capacity);
            foreach (var student in source.Students)
                copy.Enroll(new Student(student.Id));
            return copy;
        }
    }
}
