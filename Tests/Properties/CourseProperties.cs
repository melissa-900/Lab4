using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class CourseProperties
    {
        // P1 · Туди й назад
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property P1_RoundTrip_enroll_then_unenroll_restores_state(
            Course course, Student existing, Student target)
        {
            course.Enroll(existing);

            bool canEnroll = !course.IsFull && !course.IsEnrolled(target.Id);
            bool ok = true;

            if (canEnroll)
            {
                var countBefore = course.Students.Count;
                var freeBefore = course.FreeSeats;

                var enrolled = course.Enroll(target);
                course.Unenroll(target.Id);

                ok = enrolled
                  && !course.IsEnrolled(target.Id)
                  && course.IsEnrolled(existing.Id)
                  && course.Students.Count == countBefore
                  && course.FreeSeats == freeBefore;
            }

            return ok.When(canEnroll);
        }

        // P2 · Інваріант
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void P2_Invariant_enroll_sequence_respects_capacity_and_uniqueness(
            Course course, Student[] students)
        {
            foreach (var student in students)
                course.Enroll(student);

            course.Students.Count.Should().BeInRange(0, course.Capacity);
            course.FreeSeats.Should().BeInRange(0, course.Capacity);
            course.IsFull.Should().Be(course.FreeSeats == 0);
            course.Students.Select(s => s.Id).Should().OnlyHaveUniqueItems();
        }

        // P3 · Ідемпотентність
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void P3_Idempotent_enrolling_same_student_twice_changes_nothing(
            Course course, Student student)
        {
            var firstResult = course.Enroll(student);
            var countAfterFirst = course.Students.Count;
            var freeAfterFirst = course.FreeSeats;

            var secondResult = course.Enroll(new Student(student.Id));

            firstResult.Should().BeTrue();
            secondResult.Should().BeFalse();
            course.Students.Count.Should().Be(countAfterFirst);
            course.FreeSeats.Should().Be(freeAfterFirst);
        }

        // P4 · Різні шляхи
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property P4_DifferentPaths_enroll_order_gives_same_result(
            Course course, Student s1, Student s2)
        {
            bool enoughSeats = course.Capacity >= 2;
            bool ok = true;

            if (enoughSeats)
            {
                var firstOrder = Copy(course);
                var secondOrder = Copy(course);

                firstOrder.Enroll(s1);
                firstOrder.Enroll(s2);

                secondOrder.Enroll(s2);
                secondOrder.Enroll(s1);

                ok = firstOrder.Students.Count == secondOrder.Students.Count
                  && firstOrder.FreeSeats == secondOrder.FreeSeats
                  && firstOrder.IsEnrolled(s1.Id) == secondOrder.IsEnrolled(s1.Id)
                  && firstOrder.IsEnrolled(s2.Id) == secondOrder.IsEnrolled(s2.Id);
            }

            return ok.When(enoughSeats);
        }

        // P8 · Без винятків
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void P8_NoException_enroll_valid_students_never_throws(
            Course course, Student[] students)
        {
            Action act = () =>
            {
                foreach (var student in students)
                    course.Enroll(student);
            };

            act.Should().NotThrow();
        }

        // Виняток · Course.Unenroll
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Unenroll_not_enrolled_student_throws_invalid_operation(
            Course course, Student student)
        {
            Action act = () => course.Unenroll(student.Id);
            act.Should().Throw<InvalidOperationException>();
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
