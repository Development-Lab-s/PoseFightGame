using System;
using System.IO;

// Synthesises an original 120 BPM electro-funk battle loop (8 bars, seamless) as a 16-bit mono WAV.
// Kick / clap / hats / saw bass / chord stabs / arpeggio - gives the audio visualizer lows, mids and highs.
public static class BattleLoopGen
{
    const int Rate = 44100;
    const double Bpm = 120;
    const int BarsTotal = 8;
    static double Beat { get { return 60.0 / Bpm; } }
    static double[] buf;
    static int N;
    static Random rng = new Random(7);

    public static void Run(string path)
    {
        N = (int)(Rate * Beat * 4 * BarsTotal);
        buf = new double[N];

        // Am - F - C - G (two rounds); bass roots in Hz, chord tones in Hz
        double[] roots = { 55.00, 43.65, 65.41, 49.00 };
        double[][] chords =
        {
            new[] { 220.00, 261.63, 329.63 },
            new[] { 174.61, 220.00, 261.63 },
            new[] { 196.00, 261.63, 329.63 },
            new[] { 196.00, 246.94, 293.66 },
        };
        // 16th-step bass pattern: 1 = root, 2 = octave, 0 = rest
        int[] bassPattern = { 1, 0, 1, 2, 0, 1, 0, 2, 1, 0, 1, 0, 2, 1, 2, 0 };
        int[] arpOrder = { 0, 1, 2, 1, 0, 2, 1, 2 };

        double step = Beat / 4;
        for (int bar = 0; bar < BarsTotal; bar++)
        {
            int c = bar % 4;
            double barStart = bar * Beat * 4;
            for (int s = 0; s < 16; s++)
            {
                double t = barStart + s * step;
                bool beat = s % 4 == 0;
                if (beat) Kick(t);
                if (s == 4 || s == 12) Clap(t);
                if (s % 4 == 2) Hat(t, .32, .07);           // open-ish offbeat hat
                else if (s % 2 == 1) Hat(t, .12, .025);     // ghost 16ths
                if (bar == BarsTotal - 1 && s >= 12) Clap(t + step * .5); // little fill into the loop

                int b = bassPattern[s];
                if (b > 0) Bass(t, roots[c] * (b == 2 ? 2 : 1), step * .9);

                if (s == 2 || s == 7 || s == 10) Stab(t, chords[c], step * 1.4);
                if (bar >= 4 && s % 2 == 0) Arp(t, chords[c][arpOrder[(s / 2) % 8]] * 2, step * 1.6);
            }
        }

        // master: normalise + soft clip
        double peak = 0;
        for (int i = 0; i < N; i++) peak = Math.Max(peak, Math.Abs(buf[i]));
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = N * 2;
            w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(bytes);
            for (int i = 0; i < N; i++)
            {
                double x = Math.Tanh(buf[i] / peak * 1.4) * .89;
                w.Write((short)(x * 32767));
            }
        }
    }

    // writes wrap around so the loop is seamless
    static void Add(double t, double v) { int i = (int)(t * Rate); buf[((i % N) + N) % N] += v; }

    static void Kick(double t0)
    {
        double phase = 0;
        for (int i = 0; i < Rate * .4; i++)
        {
            double t = (double)i / Rate;
            double f = 45 + 110 * Math.Exp(-t * 28);
            phase += 2 * Math.PI * f / Rate;
            double env = Math.Exp(-t * 7.5);
            double click = i < 90 ? (1 - i / 90.0) * .5 : 0;
            Add(t0 + t, (Math.Sin(phase) * env + click) * 1.0);
        }
    }

    static void Clap(double t0)
    {
        double prev = 0;
        for (int i = 0; i < Rate * .22; i++)
        {
            double t = (double)i / Rate;
            double n = rng.NextDouble() * 2 - 1;
            double hp = n - prev; prev = n;                  // crude high-pass
            double env = Math.Exp(-t * 18) * (t < .012 ? .6 + .4 * Math.Sin(t * 900) : 1);
            double tone = Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-t * 30) * .4;
            Add(t0 + t, (hp * .45 + tone) * env * .55);
        }
    }

    static void Hat(double t0, double amp, double len)
    {
        double prev = 0, prev2 = 0;
        for (int i = 0; i < Rate * len * 3; i++)
        {
            double t = (double)i / Rate;
            double n = rng.NextDouble() * 2 - 1;
            double hp = n - 2 * prev + prev2; prev2 = prev; prev = n;   // second-order high-pass
            Add(t0 + t, hp * Math.Exp(-t / len * 2.2) * amp * .35);
        }
    }

    static void Bass(double t0, double f, double len)
    {
        double lp = 0;
        for (int i = 0; i < Rate * (len + .05); i++)
        {
            double t = (double)i / Rate;
            double saw = 2 * ((f * t) % 1.0) - 1;
            double sub = Math.Sin(2 * Math.PI * f * t);
            double cutoff = .04 + .25 * Math.Exp(-t * 22);           // plucky filter
            lp += (saw - lp) * cutoff;
            double env = Math.Min(1, t * 400) * (t < len ? 1 : Math.Exp(-(t - len) * 80));
            double duck = Math.Min(1, .35 + ((t0 + t) % Beat) / Beat * 1.6); // sidechain to the kick
            Add(t0 + t, (lp * .55 + sub * .5) * env * duck * .55);
        }
    }

    static void Stab(double t0, double[] notes, double len)
    {
        for (int i = 0; i < Rate * (len + .12); i++)
        {
            double t = (double)i / Rate;
            double v = 0;
            foreach (double f in notes)
            {
                double sq = Math.Sign(Math.Sin(2 * Math.PI * f * t)) * .5 + Math.Sin(2 * Math.PI * f * 1.005 * t) * .5;
                v += sq;
            }
            double env = Math.Min(1, t * 300) * Math.Exp(-t * 9);
            Add(t0 + t, v / notes.Length * env * .22);
        }
    }

    static void Arp(double t0, double f, double len)
    {
        for (int i = 0; i < Rate * (len + .1); i++)
        {
            double t = (double)i / Rate;
            double v = Math.Sin(2 * Math.PI * f * t + Math.Sin(2 * Math.PI * f * 2 * t) * 1.2 * Math.Exp(-t * 12));
            double env = Math.Min(1, t * 500) * Math.Exp(-t * 11);
            Add(t0 + t, v * env * .16);
        }
    }
}
