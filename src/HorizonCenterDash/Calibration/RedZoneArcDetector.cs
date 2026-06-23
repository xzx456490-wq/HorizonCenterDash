using System.Drawing;

namespace HorizonCenterDash.Calibration;

public static class RedZoneArcDetector
{
    private const double GaugeCenterX = 300;
    private const double GaugeCenterY = 300;
    private const double GaugeStartAngle = -222;
    private const double GaugeSweepAngle = 222;
    private const int AngleBucketCount = 240;
    private const int MinimumPixelsPerAngle = 2;
    private const int MinimumArcLength = 10;
    private const int MinimumRedPixels = 20;

    public static bool TryDetect(Bitmap bitmap, float scaleMaximumRpm, out float redZoneStartRpm)
    {
        redZoneStartRpm = 0;
        if (bitmap.Width < 500 || bitmap.Height < 500 || scaleMaximumRpm <= 0)
        {
            return false;
        }

        if (TryDetectFixedGauge(bitmap, scaleMaximumRpm, out redZoneStartRpm))
        {
            return true;
        }

        var redPixels = CollectRedZonePixels(bitmap);
        if (redPixels.Count < MinimumRedPixels)
        {
            return false;
        }

        var best = FindBestCandidate(redPixels, EnumerateEndpointCandidateCenters(redPixels, bitmap.Width, bitmap.Height), scaleMaximumRpm);
        best ??= FindBestCandidate(redPixels, EnumerateFallbackCandidateCenters(bitmap.Width, bitmap.Height), scaleMaximumRpm);
        if (best is null)
        {
            return false;
        }

        redZoneStartRpm = best.Value.RedZoneStartRpm;
        return true;
    }

    public static float RoundCalibrationRpm(float rpm) =>
        (float)(Math.Round(rpm / 25d, MidpointRounding.AwayFromZero) * 25d);

    public static bool IsPlausible(float redZoneStartRpm, float scaleMaximumRpm) =>
        float.IsFinite(redZoneStartRpm) &&
        float.IsFinite(scaleMaximumRpm) &&
        scaleMaximumRpm > 0 &&
        redZoneStartRpm >= scaleMaximumRpm * 0.5f &&
        redZoneStartRpm <= scaleMaximumRpm * 0.98f;

    private static bool TryDetectFixedGauge(Bitmap bitmap, float scaleMaximumRpm, out float redZoneStartRpm)
    {
        redZoneStartRpm = 0;
        var angleCounts = new int[AngleBucketCount];
        var contributingPoints = new List<PolarPoint>();
        var maximumMatchedX = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var deltaX = x - GaugeCenterX;
                var deltaY = y - GaugeCenterY;
                var radius = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
                if (radius is < 170 or > 260)
                {
                    continue;
                }

                if (!IsRedZoneColor(bitmap.GetPixel(x, y)))
                {
                    continue;
                }

                var angle = Math.Atan2(deltaY, deltaX) * 180 / Math.PI;
                if (angle > 90)
                {
                    angle -= 360;
                }

                var angleIndex = (int)Math.Round(angle - GaugeStartAngle);
                if (angleIndex is >= 0 and < AngleBucketCount)
                {
                    angleCounts[angleIndex]++;
                    maximumMatchedX = Math.Max(maximumMatchedX, x);
                    contributingPoints.Add(new PolarPoint(angleIndex, radius));
                }
            }
        }

        if (maximumMatchedX < bitmap.Width - 35)
        {
            return false;
        }

        var arc = FindSustainedArcStart(angleCounts);
        if (arc.Start < 0)
        {
            return false;
        }

        var radiusStats = CalculateRadiusStats(contributingPoints, arc.Start, arc.Length);
        if (radiusStats.Variance > 160)
        {
            return false;
        }

        var fraction = Math.Clamp(arc.Start / GaugeSweepAngle, 0, 1);
        redZoneStartRpm = RoundCalibrationRpm((float)(scaleMaximumRpm * fraction));
        return IsPlausible(redZoneStartRpm, scaleMaximumRpm);
    }

    private static List<Point> CollectRedZonePixels(Bitmap bitmap)
    {
        var pixels = new List<Point>();
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (IsRedZoneColor(bitmap.GetPixel(x, y)))
                {
                    pixels.Add(new Point(x, y));
                }
            }
        }

        return pixels;
    }

    private static CandidateResult? FindBestCandidate(IReadOnlyList<Point> redPixels, IEnumerable<Point> centers, float scaleMaximumRpm)
    {
        CandidateResult? best = null;
        foreach (var center in centers.Distinct())
        {
            var result = TryScoreCandidate(redPixels, center.X, center.Y, scaleMaximumRpm);
            if (result is null)
            {
                continue;
            }

            if (best is null || result.Value.Score > best.Value.Score)
            {
                best = result;
            }
        }

        return best;
    }

    private static IEnumerable<Point> EnumerateEndpointCandidateCenters(IReadOnlyList<Point> redPixels, int width, int height)
    {
        var xs = redPixels.Select(pixel => pixel.X).Order().ToArray();
        var rightEdge = xs[Math.Clamp((int)Math.Round(xs.Length * 0.97), 0, xs.Length - 1)];
        var rightSideY = redPixels
            .Where(pixel => pixel.X >= rightEdge - 14)
            .Select(pixel => pixel.Y)
            .Order()
            .ToArray();
        if (rightSideY.Length == 0)
        {
            yield break;
        }

        var endY = rightSideY[rightSideY.Length / 2];
        for (var radius = 150; radius <= 245; radius += 5)
        {
            var centerX = rightEdge - radius;
            for (var offsetX = -15; offsetX <= 15; offsetX += 5)
            {
                for (var offsetY = -30; offsetY <= 30; offsetY += 5)
                {
                    var x = centerX + offsetX;
                    var y = endY + offsetY;
                    if (x is >= 70 && y is >= 120 && x <= width - 40 && y <= height - 50)
                    {
                        yield return new Point(x, y);
                    }
                }
            }
        }
    }

    private static IEnumerable<Point> EnumerateFallbackCandidateCenters(int width, int height)
    {
        for (var y = 170; y <= Math.Min(height - 80, 390); y += 10)
        {
            for (var x = 120; x <= Math.Min(width - 80, 390); x += 10)
            {
                yield return new Point(x, y);
            }
        }
    }

    private static CandidateResult? TryScoreCandidate(IReadOnlyList<Point> redPixels, int centerX, int centerY, float scaleMaximumRpm)
    {
        var angleCounts = new int[AngleBucketCount];
        var contributingPixels = 0;
        var contributingPoints = new List<PolarPoint>();

        foreach (var pixel in redPixels)
        {
            var deltaX = pixel.X - centerX;
            var deltaY = pixel.Y - centerY;
            var radius = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
            if (radius is < 130 or > 260)
            {
                continue;
            }

            var angle = Math.Atan2(deltaY, deltaX) * 180 / Math.PI;
            if (angle > 90)
            {
                angle -= 360;
            }

            var angleIndex = (int)Math.Round(angle - GaugeStartAngle);
            if (angleIndex is >= 0 and < AngleBucketCount)
            {
                angleCounts[angleIndex]++;
                contributingPixels++;
                contributingPoints.Add(new PolarPoint(angleIndex, radius));
            }
        }

        if (contributingPixels < MinimumRedPixels)
        {
            return null;
        }

        var arc = FindSustainedArcStart(angleCounts);
        if (arc.Start < 0)
        {
            return null;
        }

        var bodyStart = EstimateBodyStart(contributingPoints, arc.Start, arc.Length);
        var fraction = Math.Clamp(bodyStart / GaugeSweepAngle, 0, 1);
        var redZoneStartRpm = RoundCalibrationRpm((float)(scaleMaximumRpm * fraction));
        if (!IsPlausible(redZoneStartRpm, scaleMaximumRpm))
        {
            return null;
        }

        var radiusStats = CalculateRadiusStats(contributingPoints, arc.Start, arc.Length);
        var radiusPriorPenalty = Math.Pow(radiusStats.Mean - 205, 2) * 0.25;
        var score = (int)Math.Round(arc.Length * 100 + arc.PixelCount * 10 - radiusStats.Variance * 2000 - radiusPriorPenalty);
        return new CandidateResult(redZoneStartRpm, score);
    }


    private static int EstimateBodyStart(IReadOnlyList<PolarPoint> points, int arcStart, int arcLength)
    {
        var arcEnd = arcStart + arcLength + 4;
        var buckets = points
            .Where(point => point.AngleIndex >= arcStart && point.AngleIndex <= arcEnd)
            .GroupBy(point => point.AngleIndex)
            .Where(group => group.Count() >= MinimumPixelsPerAngle)
            .Select(group => group.Key)
            .Order()
            .ToArray();
        if (buckets.Length < 4)
        {
            return arcStart;
        }

        var searchLimit = arcStart + Math.Max(6, (int)Math.Round(arcLength * 0.45));
        var bestGap = 0;
        var bestStart = arcStart;
        for (var index = 0; index < buckets.Length - 1; index++)
        {
            if (buckets[index] > searchLimit)
            {
                break;
            }

            var gap = buckets[index + 1] - buckets[index];
            if (gap > bestGap)
            {
                bestGap = gap;
                bestStart = buckets[index + 1];
            }
        }

        return bestGap >= 3 ? bestStart : arcStart;
    }
    private static ArcResult FindSustainedArcStart(IReadOnlyList<int> counts)
    {
        var bestStart = -1;
        var bestLength = 0;
        var bestPixelCount = 0;
        var currentStart = -1;
        var currentLength = 0;
        var currentPixelCount = 0;
        var gap = 0;

        for (var index = 0; index < counts.Count; index++)
        {
            if (counts[index] >= MinimumPixelsPerAngle)
            {
                if (currentStart < 0)
                {
                    currentStart = index;
                }

                currentLength += gap + 1;
                currentPixelCount += counts[index];
                gap = 0;
                continue;
            }

            if (currentStart >= 0 && gap < 4)
            {
                gap++;
                continue;
            }

            if (currentLength > bestLength)
            {
                bestStart = currentStart;
                bestLength = currentLength;
                bestPixelCount = currentPixelCount;
            }

            currentStart = -1;
            currentLength = 0;
            currentPixelCount = 0;
            gap = 0;
        }

        if (currentLength > bestLength)
        {
            bestStart = currentStart;
            bestLength = currentLength;
            bestPixelCount = currentPixelCount;
        }

        return bestLength >= MinimumArcLength ? new ArcResult(bestStart, bestLength, bestPixelCount) : new ArcResult(-1, 0, 0);
    }

    private static RadiusStats CalculateRadiusStats(IReadOnlyList<PolarPoint> points, int arcStart, int arcLength)
    {
        var arcEnd = arcStart + arcLength + 4;
        var count = 0;
        var sum = 0d;
        var sumSquares = 0d;

        foreach (var point in points)
        {
            if (point.AngleIndex < arcStart || point.AngleIndex > arcEnd)
            {
                continue;
            }

            count++;
            sum += point.Radius;
            sumSquares += point.Radius * point.Radius;
        }

        if (count == 0)
        {
            return new RadiusStats(0, double.MaxValue);
        }

        var mean = sum / count;
        return new RadiusStats(mean, Math.Max(0, sumSquares / count - mean * mean));
    }

    private static bool IsRedZoneColor(Color color)
    {
        var strongest = Math.Max(color.R, color.B);
        return color.R >= 120 &&
            strongest - color.G >= 35 &&
            color.R >= color.G + 35 &&
            color.B >= color.G + 10 &&
            color.G <= 150;
    }

    private readonly record struct ArcResult(int Start, int Length, int PixelCount);

    private readonly record struct PolarPoint(int AngleIndex, double Radius);

    private readonly record struct RadiusStats(double Mean, double Variance);

    private readonly record struct CandidateResult(float RedZoneStartRpm, int Score);
}