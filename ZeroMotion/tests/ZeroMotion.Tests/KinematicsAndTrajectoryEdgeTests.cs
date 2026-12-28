using Xunit;
using ZeroMotion.Kinematics;
using ZeroMotion.Math;
using ZeroMotion.Trajectory;
using ZeroMotion.Urdf;

namespace ZeroMotion.Tests
{
    public class KinematicsAndTrajectoryEdgeTests
    {
        [Fact]
        public void SCurve_HandlesZeroShortAndReverseMovesWithinBounds()
        {
            var zero = new SCurvePlanner(4, 4, 2, 3, 10);
            Assert.Equal(0, zero.TotalDuration);
            Assert.Equal(4, zero.Evaluate(0).Position);

            var shortMove = new SCurvePlanner(0, 0.01, 2, 3, 10);
            Assert.True(shortMove.TotalDuration > 0);
            Assert.Equal(0.01, shortMove.Evaluate(shortMove.TotalDuration).Position, 6);
            Assert.Equal(0, shortMove.Tv);

            var reverse = new SCurvePlanner(10, -10, 3, 4, 12);
            Assert.Equal(-10, reverse.Evaluate(reverse.TotalDuration).Position, 6);
            for (int i = 0; i <= 100; i++)
            {
                var sample = reverse.Evaluate(reverse.TotalDuration * i / 100.0);
                Assert.InRange(System.Math.Abs(sample.Velocity), 0, 3.000001);
                Assert.InRange(System.Math.Abs(sample.Acceleration), 0, 4.000001);
            }
        }

        [Fact]
        public void CcdIk_RoundTripsReachableTargetAndReportsUnreachableTarget()
        {
            var robot = RobotKinematics.CreateStandardScaraRobot();
            var target = robot.ComputeForwardKinematics(new float[] { 25, -35, -50, 10 }).EndEffectorPosition;
            var solved = NumericalInverseKinematics.SolveCcd(robot, target, maxIterations: 200, toleranceMm: 0.5f);
            Assert.True(solved.Success);
            Assert.InRange(Vec3.Distance(robot.ComputeForwardKinematics(solved.JointAngles).EndEffectorPosition, target), 0, 0.5f);

            var unreachable = NumericalInverseKinematics.SolveCcd(robot, new Vec3(5000, 5000, 5000), maxIterations: 20);
            Assert.False(unreachable.Success);
        }

        [Fact]
        public void UrdfParser_RejectsMalformedXml()
        {
            Assert.Throws<System.Xml.XmlException>(() => UrdfParser.Parse("<robot><link></robot>"));
        }
    }
}
