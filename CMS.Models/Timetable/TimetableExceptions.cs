// Author: Anushka
// Date: 2026-12-02
// Purpose: Pure dependency-free domain exception carrying structured 4-way clash details for Timetable scheduling.

using System;
using System.Collections.Generic;

namespace CMS.Models.Timetable
{
    public sealed class TimetableClashException : InvalidOperationException
    {
        public TimetableClashException(string message, IReadOnlyList<TimetableClashItemDto>? clashes = null, Exception? innerException = null)
            : base(message, innerException)
        {
            Clashes = clashes ?? Array.Empty<TimetableClashItemDto>();
        }

        public IReadOnlyList<TimetableClashItemDto> Clashes { get; }
    }
}
