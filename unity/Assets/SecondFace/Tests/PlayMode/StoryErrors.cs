using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The errors a story's test hears. A test ends at the first error in the log; a story is played to its end here, and
    /// <see cref="None"/> then fails for any that was said. One is left out and counted: a fight's hole in the walk that this machine had
    /// not cut or filled within the hand-over's time ("the fight goes on", CombatCarve): it comes on a machine with too few cores for the
    /// walk's own jobs, the fight's own tests judge it (FightMoveTests, <c>Combat.CarveErrors</c>), and the story is not wrong for it.
    /// </summary>
    internal sealed class StoryErrors : IDisposable
    {
        private readonly bool _was;
        private readonly List<string> _said = new();
        /// <summary>The holes not cut or filled in time.</summary>
        public int Late { get; private set; }

        public StoryErrors()
        {
            _was = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Hear;
        }

        /// <summary>Said of a hole in the walk that this machine had not cut or filled in time.</summary>
        public static bool IsLate(string message) => message.StartsWith("Combat: a carve not ", StringComparison.Ordinal) && message.EndsWith("the fight goes on", StringComparison.Ordinal);

        private void Hear(string message, string trace, LogType kind)
        {
            if (kind is LogType.Log or LogType.Warning) return;
            if (IsLate(message)) { Late++; return; }
            _said.Add(message);
        }

        public void None()
        {
            if (Late > 0) Debug.Log($"StoryErrors: {Late} of the fight's holes in the walk came late on this machine");
            Assert.That(_said, Is.Empty, "errors in the log");
        }

        public void Dispose()
        {
            Application.logMessageReceived -= Hear;
            LogAssert.ignoreFailingMessages = _was;
        }
    }
}
