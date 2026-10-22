using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    public static class FittedDialoguePages
    {
        public static List<string> Split(string source,Func<string,bool> fits)
        {
            source=source??"";var pages=new List<string>();int offset=0;
            if(source.Length==0){pages.Add("");return pages;}
            while(offset<source.Length)
            {
                string remaining=source.Substring(offset);
                if(fits(remaining)){pages.Add(remaining);break;}
                int low=1,high=remaining.Length,best=1;
                while(low<=high)
                {
                    int middle=(low+high)/2;
                    if(fits(remaining.Substring(0,middle))){best=middle;low=middle+1;}else high=middle-1;
                }
                int end=best;
                for(int index=best-1;index>=best/2;index--)
                    if(char.IsWhiteSpace(remaining[index])){end=index+1;break;}
                pages.Add(remaining.Substring(0,end));offset+=end;
            }
            return pages;
        }
    }
}
