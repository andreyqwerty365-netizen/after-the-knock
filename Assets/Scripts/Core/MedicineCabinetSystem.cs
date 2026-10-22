using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    public static class MedicineCabinetSystem
    {
        public const double Open=.95,Closed=.05;
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>D.Map(D.Get(state,"flags"));
        public static int TargetIndex(Dictionary<string,object> state)
        {
            // No layout flag means an existing cabinet keeps its original shelf contents.
            var f=Flags(state);int initial=Enabled(state)?0:Math.Abs(D.I(D.Map(D.Get(state,"modernization")),"seed",0)%3);
            int index=D.I(f,"medicine_cabinet_target",initial);return index>=0&&index<3?index:0;
        }
        public static bool Enabled(Dictionary<string,object> state)=>D.B(Flags(state),"medicine_cabinet_flow");
        public static bool Ready(Dictionary<string,object> state)
        {
            var f=Flags(state);
            int target=TargetIndex(state);
            return Enabled(state)&&D.I(f,"medicine_cabinet_selected",-1)==target&&D.B(f,"medicine_cabinet_read_"+target)&&D.F(f,"medicine_cabinet_door")<=Closed&&D.F(f,"medicine_cabinet_latch")<=Closed&&D.I(f,"medicine_cabinet_held",-1)==-1;
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var f=Flags(state);int target=TargetIndex(state);var result=C.Obj("enabled",Enabled(state),"latch",D.F(f,"medicine_cabinet_latch"),"door",D.F(f,"medicine_cabinet_door"),"held",D.I(f,"medicine_cabinet_held",-1),"selected",D.I(f,"medicine_cabinet_selected",-1),"ready",Ready(state),"target_index",target);
            for(int i=0;i<3;i++){result["angle_"+i]=D.F(f,"medicine_cabinet_angle_"+i);result["read_"+i]=D.B(f,"medicine_cabinet_read_"+i);result["status_"+i]=(i-target+3)%3;}
            return result;
        }
        internal static bool Unit(Dictionary<string,object> payload,string key)
        {return C.Number(D.Get(payload,key))&&D.F(payload,key)>=0&&D.F(payload,key)<=1;}
        internal static bool Index(Dictionary<string,object> payload)
        {double value=D.F(payload,"index",-1);return C.Number(D.Get(payload,"index"))&&value>=0&&value<=2&&value==Math.Floor(value);}
        internal static bool LabelVisible(double angle)=>angle>=.4&&angle<=.6;
    }

    public sealed partial class GameModel
    {
        public Dictionary<string,object> MedicineCabinetSnapshot()=>MedicineCabinetSystem.Snapshot(State);
        ActionResult PerformMedicineCabinet(string action,Dictionary<string,object> payload)
        {
            if(action!="medicine_cabinet_enable"&&action!="medicine_cabinet_move"&&action!="medicine_cabinet_pick"&&action!="medicine_cabinet_rotate"&&action!="medicine_cabinet_observe"&&action!="medicine_cabinet_place"&&action!="medicine_cabinet_return")return null;
            var f=C.M(State,"flags");
            if(action=="medicine_cabinet_enable")
            {
                if(MedicineCabinetSystem.Enabled(State))return new ActionResult(true,"");
                f["medicine_cabinet_target"]=Math.Abs(D.I(D.Map(D.Get(State,"modernization")),"seed",0)%3);
                f["medicine_cabinet_flow"]=true;f["medicine_cabinet_latch"]=0d;f["medicine_cabinet_door"]=0d;f["medicine_cabinet_held"]=-1;f["medicine_cabinet_selected"]=-1;
                for(int i=0;i<3;i++){f["medicine_cabinet_angle_"+i]=0d;f["medicine_cabinet_read_"+i]=false;}
                AutoSave();return Success("Открою медицинский шкафчик и прочитаю этикетки.");
            }
            if(!MedicineCabinetSystem.Enabled(State)||D.S(payload,"source")!="medicine_cabinet")return Error("Здесь нет доступного медицинского шкафчика.");
            int held=D.I(f,"medicine_cabinet_held",-1);
            if(action=="medicine_cabinet_move")
            {
                string part=D.S(payload,"part");if(part!="latch"&&part!="door")return Error("Эту деталь шкафчика нельзя сдвинуть.");
                if(!MedicineCabinetSystem.Unit(payload,"value"))return Error("Движение за пределами хода детали.");
                double value=D.F(payload,"value"),current=D.F(f,"medicine_cabinet_"+part);
                if(part=="door"&&value>current&&D.F(f,"medicine_cabinet_latch")<MedicineCabinetSystem.Open)return Error("Сначала полностью освободите защёлку.");
                if(part=="door"&&value<current&&held!=-1)return Error("Сначала верните флакон в шкафчик или поставьте на поднос.");
                if(part=="latch"&&value<current&&D.F(f,"medicine_cabinet_door")>MedicineCabinetSystem.Closed)return Error("Сначала закройте дверцу, затем защёлку.");
                if(value==current)return new ActionResult(true,"");
                f["medicine_cabinet_"+part]=value;
            }
            else if(action=="medicine_cabinet_return")
            {
                if(held==-1)return new ActionResult(true,"");
                f["medicine_cabinet_held"]=-1;
            }
            else
            {
                if(!MedicineCabinetSystem.Index(payload))return Error("Выберите флакон из этого шкафчика.");
                int index=(int)D.F(payload,"index");
                if(action=="medicine_cabinet_pick")
                {
                    if(D.F(f,"medicine_cabinet_door")<MedicineCabinetSystem.Open)return Error("Сначала полностью откройте дверцу шкафчика.");
                    if(held!=-1)return Error("Сначала верните флакон из руки.");
                    f["medicine_cabinet_held"]=index;
                    if(D.I(f,"medicine_cabinet_selected",-1)==index)f["medicine_cabinet_selected"]=-1;
                }
                else
                {
                    if(held!=index)return Error("Сначала возьмите этот флакон в руку.");
                    if(action=="medicine_cabinet_rotate")
                    {
                        if(!MedicineCabinetSystem.Unit(payload,"value"))return Error("Поворот флакона за пределами допустимого диапазона.");
                        double angle=D.F(payload,"value");if(angle==D.F(f,"medicine_cabinet_angle_"+index))return new ActionResult(true,"");
                        f["medicine_cabinet_angle_"+index]=angle;
                    }
                    else if(action=="medicine_cabinet_observe")
                    {
                        if(!MedicineCabinetSystem.Unit(payload,"angle")||!MedicineCabinetSystem.LabelVisible(D.F(payload,"angle"))||!MedicineCabinetSystem.LabelVisible(D.F(f,"medicine_cabinet_angle_"+index)))return Error("Поверните флакон этикеткой к себе.");
                        if(D.B(f,"medicine_cabinet_read_"+index))return new ActionResult(true,"");
                        f["medicine_cabinet_read_"+index]=true;
                    }
                    else
                    {
                        if(!D.B(f,"medicine_cabinet_read_"+index))return Error("Сначала прочитайте этикетку флакона.");
                        if(index!=MedicineCabinetSystem.TargetIndex(State))return Error("Этот препарат не подходит. Верните флакон и осмотрите другой.");
                        f["medicine_cabinet_selected"]=index;f["medicine_cabinet_held"]=-1;
                    }
                }
            }
            AutoSave();return Success(MedicineCabinetSystem.Ready(State)?"Нужный препарат на подносе, шкафчик закрыт. Можно выбрать поручение по лечению.":"Предмет медицинского шкафчика перемещён.");
        }
    }
}
