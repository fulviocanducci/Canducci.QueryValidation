using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests.Providers.Infrastructure
{
    public sealed class SqlCaptureLogger
    {
        private readonly List<string> _commands = new List<string>();

        public string Commands => string.Join("\n", _commands);

        public void Capture(string message)
        {
            if (!message.Contains("Executed DbCommand"))
            {
                return;
            }

            _commands.Add(message);
            TestContext.Progress.WriteLine(message);
        }

        public void Clear()
        {
            _commands.Clear();
        }
    }
}
