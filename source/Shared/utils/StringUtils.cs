using System;
using System.Linq;

namespace Shared.utils
{
    public static class StringUtils
    {
        public static bool ContainsIgnoreCase(this string self, string val)
            => self.IndexOf(val, StringComparison.InvariantCultureIgnoreCase) != -1;

        public static bool EqualsIgnoreCase(this string self, string val)
            => self.Equals(val, StringComparison.InvariantCultureIgnoreCase);
    }
}
