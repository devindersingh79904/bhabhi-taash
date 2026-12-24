using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Session
{
    /// <summary>Remembers every number it hands out. While replaying it repeats saved numbers instead of drawing new ones.</summary>
    internal sealed class RecordedRandom : IRandomSource
    {
        private readonly IRandomSource _source;
        private readonly List<int> _numbers = new List<int>();
        private Queue<int> _replay;

        public RecordedRandom(IRandomSource source, IEnumerable<int> replay = null)
        {
            _source = source;
            if (replay != null) _replay = new Queue<int>(replay);
        }

        public IReadOnlyList<int> Numbers => _numbers;

        /// <summary>Forgets the numbers used for the shuffle; the dealt hands are saved instead.</summary>
        public void Clear() => _numbers.Clear();

        /// <summary>Ends the replay. False when saved numbers are left over.</summary>
        public bool FinishReplay()
        {
            bool complete = _replay.Count == 0;
            _replay = null;
            return complete;
        }

        public int NextNonNegativeBelow(int exclusiveMax)
        {
            int number = _replay == null ? _source.NextNonNegativeBelow(exclusiveMax) : _replay.Count > 0 ? _replay.Dequeue() : -1;
            if (number < 0 || number >= exclusiveMax) throw new InvalidOperationException("the saved draws do not fit the saved moves");
            _numbers.Add(number);
            return number;
        }
    }
}
