using System;

namespace BirdcageCore
{
    public class MathChallenge
    {
        public string Prompt { get; private set; }
        public int Answer { get; private set; }

        public MathChallenge(string prompt, int answer)
        {
            Prompt = prompt;
            Answer = answer;
        }

        public bool IsCorrect(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
            {
                return false;
            }
            int parsed;
            if (!int.TryParse(rawInput.Trim(), out parsed))
            {
                return false;
            }
            return parsed == Answer;
        }

        public static MathChallenge Generate(Random rng)
        {
            if (rng == null)
            {
                rng = new Random();
            }

            int kind = rng.Next(0, 3);
            if (kind == 0)
            {
                int a = rng.Next(23, 69);
                int b = rng.Next(4, 10);
                int c = rng.Next(14, 50);
                bool subtract = rng.Next(0, 2) == 0;
                if (subtract)
                {
                    return new MathChallenge(string.Format("{0} × {1} − {2}", a, b, c), a * b - c);
                }
                return new MathChallenge(string.Format("{0} × {1} + {2}", a, b, c), a * b + c);
            }
            if (kind == 1)
            {
                int a = rng.Next(13, 25);
                int b = rng.Next(12, 20);
                return new MathChallenge(string.Format("{0} × {1}", a, b), a * b);
            }

            int x = rng.Next(145, 390);
            int y = rng.Next(47, 139);
            int z = rng.Next(29, 95);
            return new MathChallenge(string.Format("{0} − {1} + {2}", x, y, z), x - y + z);
        }

        public static MathChallenge Generate()
        {
            return Generate(new Random());
        }
    }
}

