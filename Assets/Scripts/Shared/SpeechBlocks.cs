using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AfterTheKnock
{
    public static class SpeechBlocks
    {
        public static List<string> Split(string source,int maximum=220)
        {
            var blocks=new List<string>();if(string.IsNullOrWhiteSpace(source))return blocks;maximum=Math.Max(64,maximum);
            foreach(string paragraph in Regex.Split(source,@"\r?\n\s*\r?\n"))
            {
                int start=0;
                foreach(Match speaker in Regex.Matches(paragraph,@"(?<!\p{L})[А-ЯЁA-Z][\p{L}-]{0,24}(?: [А-ЯЁA-Z][\p{L}-]{0,24}){0,2}:\s*"))
                {
                    if(speaker.Index>start)Append(blocks,paragraph.Substring(start,speaker.Index-start),maximum);
                    start=speaker.Index;
                }
                Append(blocks,paragraph.Substring(start),maximum);
            }
            return blocks;
        }
        static void Append(List<string> blocks,string source,int maximum)
        {
            string rest=source.Trim();
            while(rest.Length>maximum)
            {
                int end=rest.LastIndexOfAny(new[]{'.','!','?','…'},maximum-1,maximum);
                if(end<maximum/3)end=rest.LastIndexOf(' ',maximum-1,maximum);
                if(end<1)end=maximum;else end++;
                blocks.Add(rest.Substring(0,end).Trim());rest=rest.Substring(end).TrimStart();
            }
            if(rest.Length>0)blocks.Add(rest);
        }

        public static string ConsumedKey(string speaker,string source)
        {
            using(var hash=SHA256.Create())
                return "presentation_speech_"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes((speaker??"")+"\0"+(source??"")))).Replace("-","").ToLowerInvariant();
        }
    }
}
