using System.Globalization;

namespace RoyaClinic.Website.Helpers
{
    public static class PersianDateHelper
    {
        private static readonly PersianCalendar _persianCalendar = new();

        public static readonly string[] Months =
            { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };

        /// <summary>In the order of <see cref="DayOfWeek"/>.</summary>
        public static readonly string[] Days = { "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };

        /// <summary>The month of a date, as in "دی 1405".</summary>
        public static string Month(DateTime date) => $"{Months[_persianCalendar.GetMonth(date) - 1]} {_persianCalendar.GetYear(date)}";

        /// <summary>A date for reading, as in "8 دی 1405". The year of today is left out.</summary>
        public static string InWords(DateTime date)
        {
            var year = _persianCalendar.GetYear(date);
            return $"{_persianCalendar.GetDayOfMonth(date)} {Months[_persianCalendar.GetMonth(date) - 1]}" + (year == _persianCalendar.GetYear(DateTime.Now) ? "" : $" {year}");
        }
        
        // Persian numerals to English numerals mapping
        private static readonly Dictionary<char, char> PersianToEnglishDigits = new()
        {
            {'۰', '0'}, {'۱', '1'}, {'۲', '2'}, {'۳', '3'}, {'۴', '4'},
            {'۵', '5'}, {'۶', '6'}, {'۷', '7'}, {'۸', '8'}, {'۹', '9'}
        };

        /// <summary>
        /// Converts Persian numerals (۰-۹) to English numerals (0-9)
        /// </summary>
        public static string ConvertPersianToEnglishNumbers(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            var result = new char[input.Length];
            for (int i = 0; i < input.Length; i++)
            {
                if (PersianToEnglishDigits.TryGetValue(input[i], out var englishDigit))
                {
                    result[i] = englishDigit;
                }
                else
                {
                    result[i] = input[i];
                }
            }
            return new string(result);
        }

        /// <summary>
        /// Checks if a string contains Persian numerals
        /// </summary>
        public static bool ContainsPersianNumerals(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            return input.Any(c => PersianToEnglishDigits.ContainsKey(c));
        }

        /// <summary>
        /// Checks if a date string appears to be in Persian date format (YYYY/MM/DD or YYYY-MM-DD)
        /// Persian dates typically have years starting from 1300+
        /// </summary>
        public static bool IsPersianDate(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return false;

            // Convert Persian numerals to English for parsing
            dateString = ConvertPersianToEnglishNumbers(dateString);

            string[] parts;
            if (dateString.Contains('/'))
            {
                parts = dateString.Split('/');
            }
            else if (dateString.Contains('-'))
            {
                parts = dateString.Split('-');
            }
            else
            {
                return false;
            }

            if (parts.Length != 3)
                return false;

            // Try to parse the year
            if (int.TryParse(parts[0].Trim(), out int year))
            {
                // Persian calendar years typically range from 1300 to 1500+
                // Gregorian years in DateTime strings would be 1900-2100+
                return year >= 1300 && year < 2000;
            }

            return false;
        }

        /// <summary>
        /// Converts Persian date string to Gregorian DateTime
        /// Supports formats: YYYY/MM/DD or YYYY-MM-DD
        /// </summary>
        public static DateTime? PersianToGregorian(string persianDateStr, TimeSpan? time = null)
        {
            if (string.IsNullOrWhiteSpace(persianDateStr))
                return null;

            try
            {
                // Convert Persian numerals to English
                persianDateStr = ConvertPersianToEnglishNumbers(persianDateStr);

                // Parse the date parts
                string[] parts;
                if (persianDateStr.Contains('/'))
                {
                    parts = persianDateStr.Split('/');
                }
                else if (persianDateStr.Contains('-'))
                {
                    parts = persianDateStr.Split('-');
                }
                else
                {
                    return null;
                }

                if (parts.Length != 3)
                    return null;

                if (!int.TryParse(parts[0].Trim(), out int year) ||
                    !int.TryParse(parts[1].Trim(), out int month) ||
                    !int.TryParse(parts[2].Trim(), out int day))
                {
                    return null;
                }

                // Validate Persian date range
                if (year < 1300 || year > 1500 || month < 1 || month > 12 || day < 1 || day > 31)
                    return null;

                // Convert Persian date to Gregorian using PersianCalendar
                var gregorianDate = _persianCalendar.ToDateTime(year, month, day, 
                    time?.Hours ?? 0, 
                    time?.Minutes ?? 0, 
                    time?.Seconds ?? 0, 
                    0);

                return gregorianDate;
            }
            catch (ArgumentOutOfRangeException)
            {
                // Invalid date
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Ensures a DateTime value is in Gregorian format
        /// If the value appears to be a Persian date (based on parsing the original string), converts it
        /// </summary>
        public static DateTime EnsureGregorianDate(DateTime dateTime, string? originalDateString = null)
        {
            // If original string was provided, check if it was Persian
            if (!string.IsNullOrWhiteSpace(originalDateString))
            {
                if (IsPersianDate(originalDateString))
                {
                    var converted = PersianToGregorian(originalDateString, dateTime.TimeOfDay);
                    if (converted.HasValue)
                    {
                        return converted.Value;
                    }
                }
            }

            // If dateTime looks suspicious (year < 1900 or > 2100), it might be incorrectly parsed
            // But since we can't determine the original format, we'll trust the DateTime value
            return dateTime;
        }

        /// <summary>
        /// Converts DateTime to Persian date string
        /// </summary>
        public static string GregorianToPersian(DateTime dateTime, string format = "yyyy/MM/dd")
        {
            var year = _persianCalendar.GetYear(dateTime);
            var month = _persianCalendar.GetMonth(dateTime);
            var day = _persianCalendar.GetDayOfMonth(dateTime);

            return format
                .Replace("yyyy", year.ToString("D4"))
                .Replace("MM", month.ToString("D2"))
                .Replace("dd", day.ToString("D2"))
                .Replace("yy", (year % 100).ToString("D2"))
                .Replace("M", month.ToString())
                .Replace("d", day.ToString());
        }
    }
}

