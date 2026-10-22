using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace AfterTheKnock
{
    public static class DialoguePages
    {
        public static List<string> Split(string source,int maximum=240)
        {
            var pages=new List<string>();
            foreach(string paragraph in Regex.Split(source??"",@"\r?\n\s*\r?\n"))
            {
                string rest=paragraph.Trim();int paragraphStart=pages.Count;
                while(rest.Length>maximum)
                {
                    int end=rest.LastIndexOfAny(new[]{'.','!','?',' '},maximum-1,maximum);
                    if(end<maximum/3)end=maximum;else end++;
                    pages.Add(rest.Substring(0,end).Trim());rest=rest.Substring(end).TrimStart();
                }
                // A small tail belongs to a balanced pair of pages, rather than
                // forcing another click for the last word of a spoken sentence.
                if(rest.Length>0&&rest.Length<Math.Min(80,maximum/3)&&pages.Count>paragraphStart)
                {
                    string combined=pages[pages.Count-1]+" "+rest;int midpoint=combined.Length/2;
                    int split=combined.LastIndexOfAny(new[]{'.','!','?'},midpoint);
                    if(split<combined.Length-maximum||split<midpoint/2)split=combined.LastIndexOf(' ',midpoint);
                    if(split<combined.Length-maximum||split<1)split=midpoint;else split++;
                    pages[pages.Count-1]=combined.Substring(0,split).Trim();rest=combined.Substring(split).TrimStart();
                }
                if(rest.Length>0)pages.Add(rest);
            }
            if(pages.Count==0)pages.Add("…");return pages;
        }
    }
}
