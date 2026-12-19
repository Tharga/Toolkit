using System;

namespace Tharga.Toolkit
{
    /// <summary>
    /// The time zone clock times are shown in, by the <c>ToLocal*String</c> extensions and by every Tharga view.
    /// </summary>
    /// <remarks>
    /// Defaults to the server's own zone (<see cref="TimeZoneInfo.Local"/>), so nothing changes until a host sets it.
    /// A host that runs in UTC, for example on Azure App Service, sets it once at startup to its users' zone:
    /// <code>DisplayTimeZone.Current = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");</code>
    /// Only what is shown is converted. Stored values and the server's own clock are left as they are.
    /// </remarks>
    public static class DisplayTimeZone
    {
        private static volatile TimeZoneInfo _current;

        /// <summary>
        /// The zone clock times are shown in. Setting <c>null</c> goes back to the server's zone.
        /// </summary>
        public static TimeZoneInfo Current
        {
            get => _current ?? TimeZoneInfo.Local;
            set => _current = value;
        }

        /// <summary>The current time in the display zone. Use it in views instead of <see cref="DateTime.Now"/>.</summary>
        public static DateTime Now => DateTime.UtcNow.ToDisplayTime();

        /// <summary>Today's date in the display zone. Use it in views instead of <see cref="DateTime.Today"/>.</summary>
        public static DateTime Today => Now.Date;
    }
}
