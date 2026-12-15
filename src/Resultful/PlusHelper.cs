using System;
using System.Collections.Generic;
using System.Text;

namespace Resultful
{
    internal static class PlusHelper
    {
        //This may need to be moved, it is nothing to do with results
        internal static T Plus<T>(this T left, T right)
            where T : IPlus<T, T>
            => left.Plus(right);
    }
}
