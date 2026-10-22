using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public static class RationCrateSystem
    {
        public const double Open=.95,Closed=.05;
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>D.Map(D.Get(state,"flags"));
        public static bool Enabled(Dictionary<string,object> state)=>D.B(Flags(state),"ration_crate_flow");
        public static bool Ready(Dictionary<string,object> state)
        {
            var f=Flags(state);return Enabled(state)&&D.F(f,"ration_crate_lid")<=Closed&&D.F(f,"ration_crate_latch_left")<=Closed&&D.F(f,"ration_crate_latch_right")<=Closed&&Enumerable.Range(0,3).Count(i=>D.S(f,"ration_crate_package_"+i)=="stock")==2&&Enumerable.Range(0,3).Count(i=>D.S(f,"ration_crate_package_"+i)=="reject")==1;
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var f=Flags(state);return C.Obj("enabled",Enabled(state),"job",D.S(f,"ration_crate_job"),"latch_left",D.F(f,"ration_crate_latch_left"),"latch_right",D.F(f,"ration_crate_latch_right"),"lid",D.F(f,"ration_crate_lid"),"package_0",D.S(f,"ration_crate_package_0"),"package_1",D.S(f,"ration_crate_package_1"),"package_2",D.S(f,"ration_crate_package_2"),"ready",Ready(state),"done",D.B(f,"ration_crate_done"),"repeat",D.B(f,"ration_crate_repeat"));
        }
        internal static string JobProblem(Dictionary<string,object> state,string id)
        {return Enabled(state)&&D.S(Flags(state),"ration_crate_job")==id&&!Ready(state)?"Сначала разберите паёк: целые упаковки отложите в запас, повреждённую отдельно; закройте ящик и обе скобы.":"";}
        internal static void Complete(Dictionary<string,object> state,string id)
        {if(Enabled(state)&&D.S(Flags(state),"ration_crate_job")==id){var f=C.M(state,"flags");f["ration_crate_done"]=true;f["ration_crate_mastered"]=true;}}
    }

    public sealed partial class GameModel
    {
        public Dictionary<string,object> RationCrateSnapshot()=>RationCrateSystem.Snapshot(State);
        ActionResult PerformRationCrate(string action,Dictionary<string,object> payload)
        {
            if(action!="ration_crate_enable"&&action!="ration_crate_move"&&action!="ration_crate_place")return null;
            var f=C.M(State,"flags");
            if(action=="ration_crate_enable")
            {
                string id=D.S(payload,"id");var job=DayJobs().FirstOrDefault(x=>D.S(x,"id")==id&&D.F(C.M(x,"reward"),"food")>0);
                if(job==null&&(id!=NightPreparationSystem.RationsJob||NightPreparationSystem.Offer(State,id).Count==0))return Error("Это дело по разбору пайка сейчас недоступно или уже выполнено.");
                if(RationCrateSystem.Enabled(State)&&D.S(f,"ration_crate_job")==id)return Success("Этот ящик с пайком уже подготовлен.");
                f["ration_crate_repeat"]=D.B(f,"ration_crate_mastered");
                f["ration_crate_flow"]=true;f["ration_crate_job"]=id;f["ration_crate_latch_left"]=0d;f["ration_crate_latch_right"]=0d;f["ration_crate_lid"]=0d;
                for(int i=0;i<3;i++)f["ration_crate_package_"+i]="";
                f["ration_crate_done"]=false;AutoSave();return Success("Освобожу обе скобы и осмотрю упаковки в ящике.");
            }
            if(!RationCrateSystem.Enabled(State)||D.S(payload,"source")!="ration_crate")return Error("Здесь нет подготовленного ящика с пайком.");
            if(NightPreparationSystem.IsJob(D.S(f,"ration_crate_job"))&&(!NightPreparationSystem.CanPrepare(State)||NightPreparationSystem.Resolved(State,"rations")))return Error("Решение о ночных пайках уже принято или подготовка сейчас недоступна.");
            if(D.B(f,"ration_crate_done"))return Error("Этот ящик уже разобран, работа учтена в запасах.");
            if(action=="ration_crate_place")
            {
                object rawIndex=D.Get(payload,"index");if(!C.Number(rawIndex))return Error("Выберите упаковку из этого ящика.");
                double indexValue=D.F(payload,"index");if(double.IsNaN(indexValue)||double.IsInfinity(indexValue)||indexValue<0||indexValue>2||indexValue!=Math.Floor(indexValue))return Error("Такой упаковки в ящике нет.");
                if(D.F(f,"ration_crate_lid")<RationCrateSystem.Open)return Error("Сначала полностью откройте крышку ящика.");
                int index=(int)indexValue;string bin=D.S(payload,"bin"),key="ration_crate_package_"+index;
                if(!(D.Get(payload,"bin") is string)||bin!="stock"&&bin!="reject"&&bin!="")return Error("Выберите лоток для упаковки.");
                if(D.S(f,key)==bin)return Success("Упаковка уже лежит на своём месте.");
                if(bin.Length>0&&Enumerable.Range(0,3).Count(i=>i!=index&&D.S(f,"ration_crate_package_"+i)==bin)>=(bin=="stock"?2:1))return Error(bin=="stock"?"В запасе место для двух упаковок. Верните одну в ящик, чтобы изменить выбор.":"Отдельный лоток занят. Верните упаковку в ящик, чтобы изменить выбор.");
                f[key]=bin;AutoSave();return Success(bin==""?"Упаковка возвращена в ящик.":bin=="reject"?"Упаковка отложена отдельно.":"Упаковка отложена в запас.");
            }
            string part=D.S(payload,"part");if(part!="latch_left"&&part!="latch_right"&&part!="lid")return Error("Эту деталь ящика нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            if(part=="lid"&&value>0&&(D.F(f,"ration_crate_latch_left")<RationCrateSystem.Open||D.F(f,"ration_crate_latch_right")<RationCrateSystem.Open))return Error("Сначала полностью освободите обе скобы ящика.");
            if(part!="lid"&&value<D.F(f,"ration_crate_"+part)&&D.F(f,"ration_crate_lid")>RationCrateSystem.Closed)return Error("Сначала опустите крышку, затем закройте скобы.");
            f["ration_crate_"+part]=value;AutoSave();return Success(RationCrateSystem.Ready(State)?"Паёк разобран, ящик закрыт. Можно закончить работу.":"Деталь ящика сдвинута.");
        }
    }
}
