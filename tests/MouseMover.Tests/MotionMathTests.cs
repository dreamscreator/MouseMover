using System.Drawing;
using MouseMover.Engine;
using Xunit;

namespace MouseMover.Tests;

public class MotionMathTests
{
    [Fact]
    public void EaseInOutCubic_BoundariesAndMonotonicity()
    {
        Assert.Equal(0.0, MotionMath.EaseInOutCubic(0.0), 6);
        Assert.Equal(0.5, MotionMath.EaseInOutCubic(0.5), 6);
        Assert.Equal(1.0, MotionMath.EaseInOutCubic(1.0), 6);
        Assert.Equal(0.0, MotionMath.EaseInOutCubic(-0.5), 6);
        Assert.Equal(1.0, MotionMath.EaseInOutCubic(1.5), 6);

        double prev = 0.0;
        for (int i = 1; i <= 20; i++)
        {
            double val = MotionMath.EaseInOutCubic(i / 20.0);
            Assert.True(val >= prev);
            prev = val;
        }
    }

    [Fact]
    public void Interpolate_SupportsNegativeCoordinates()
    {
        var start = new Point(-1000, -500);
        var end = new Point(1000, 500);

        Assert.Equal(start, MotionMath.Interpolate(start, end, 0.0));
        Assert.Equal(new Point(0, 0), MotionMath.Interpolate(start, end, 0.5));
        Assert.Equal(end, MotionMath.Interpolate(start, end, 1.0));
    }
}
