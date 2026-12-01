using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace YTDownloader.Infrastructure.Extensions;

public static class StringExtensions
{
    extension(string text)
    {
        public string Slugify(string joinChar = "-")
        {
            string str = text.RemoveAccent().ToLower();
            str = Regex.Replace(str, @"[^a-z0-9\s\p{Pd}]", "");
            str = Regex.Replace(str, @"[\s\p{Pd}]+", " ").Trim();
            str = str.Substring(0, str.Length <= 45 ? str.Length : 45).Trim();
            return str.Replace(" ", joinChar);
        }

        public string RemoveAccent()
        {
            string stFormD = text.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();

            for (int ich = 0; ich < stFormD.Length; ich++)
            {
                UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(stFormD[ich]);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(stFormD[ich]);
                }
            }

            return (sb.ToString().Normalize(NormalizationForm.FormC));
        }
    }
}
