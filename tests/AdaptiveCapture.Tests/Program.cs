using System;
using HiveBabble.Capture;

int checks = 0;
void Check(bool passed, string name)
{
    if (!passed) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
    checks++;
}
var policy = new AdaptiveCapture();
var pixels = new byte[800 * 400 * 4];
policy.Configure(750, true);
Check(policy.Observe(pixels, 800, 400).ShouldProcess, "first frame");
Check(policy.IntervalMs == 750, "starts at requested 750 ms");
for (int i=0; i<2; i++) Check(!policy.Observe(pixels, 800, 400).ShouldProcess, "exact identical skip " + i);
Check(policy.IntervalMs == 750, "active cadence during short static period");
Check(!policy.Observe(pixels,800,400).ShouldProcess && policy.IntervalMs == 1125, "idle step 1 after 3 identical captures");
for (int i=0; i<3; i++) policy.Observe(pixels,800,400);
Check(policy.IntervalMs == 1200, "idle cap 1200 ms for default");
pixels[456789] = 1;
Check(policy.Observe(pixels,800,400).ShouldProcess && policy.IntervalMs==750, "one changed byte (tiny digit/subtitle proxy) never skipped; wakes active cadence");
Check(!policy.Observe(pixels,800,400).ShouldProcess, "unchanged tiny update skipped after first");
Check(policy.Observe(pixels,800,400,true).ShouldProcess && policy.IntervalMs==750, "forced translation");
Check(policy.Observe(pixels,400,800).ShouldProcess, "same bytes with different geometry");
policy.Invalidate();
Check(policy.Observe(pixels,400,800).ShouldProcess, "move/settings reset requires redraw");
for(int i=0;i<9;i++) policy.Observe(pixels,400,800);
policy.ResetCadence();
Check(policy.IntervalMs == 750 && !policy.Observe(pixels,400,800).ShouldProcess, "stop/start resets delay, not unchanged content");
policy.Configure(750,false);
for(int i=0;i<10;i++) policy.Observe(pixels,400,800);
Check(policy.IntervalMs==750, "fixed interval opt-out");
policy.Configure(2000,true);
for(int i=0;i<10;i++) policy.Observe(pixels,400,800);
Check(policy.IntervalMs==2000, "honor deliberately slower user interval");
policy.Configure(100,true);
policy.Invalidate(); policy.Observe(pixels,400,800);
for(int i=0;i<20;i++) policy.Observe(pixels,400,800);
Check(policy.IntervalMs==200, "bounded 2x fast custom interval");
policy.Configure(-1,true); Check(policy.IntervalMs==100, "clamp minimum");
policy.Configure(50000,true); Check(policy.IntervalMs==10000, "clamp maximum");
// Model a perfectly static screen for 60 s; this is scheduling math, not CPU data.
static int CountScheduledCaptures(bool adaptive)
{
    var p = new AdaptiveCapture();
    p.Configure(750, adaptive);
    var frame = new byte[16];
    int t = 0, captures = 0;
    while (t <= 60000)
    {
        p.Observe(frame, 2, 2);
        captures++;
        t += p.IntervalMs;
    }
    return captures;
}
int fixedCount = CountScheduledCaptures(false), adaptiveCount = CountScheduledCaptures(true);
Check(adaptiveCount < fixedCount, "static scheduling reduces poll count");
Console.WriteLine($"Synthetic 60 s: fixed={fixedCount} scheduled captures, adaptive={adaptiveCount}; no CPU or Windows latency measured.");
Console.WriteLine($"{checks} checks passed.");
