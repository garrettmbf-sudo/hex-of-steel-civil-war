using System;
using HarmonyLib;
using TMPro;

namespace GatesOfGeorgia.Field {
    // Field Command information only; never expose enemy readiness through hover.
    internal sealed class Readout {
        const string Id="ana.hexofsteel.brotherton.field.readout.1";
        Harmony harmony;
        static FieldSettings settings;
        public void Start(FieldSettings s) {
            try {
                var m=AccessTools.Method(typeof(HoverUnitUI),"Show",new[]{typeof(UnitGO)});
                var f=AccessTools.Field(typeof(HoverUnitUI),"_unitName_text");
                if(m==null||m.ReturnType!=typeof(void)||f==null||!typeof(TMP_Text).IsAssignableFrom(f.FieldType)) {
                    ModStore.Note("Field readout unavailable; native tooltip kept."); return;
                }
                settings=s;harmony=new Harmony(Id);
                harmony.Patch(m,postfix:new HarmonyMethod(typeof(Readout),nameof(AfterHover)){priority=Priority.Last});
            } catch(Exception e) { Stop();ModStore.Note("Field readout not armed: "+e.Message); }
        }
        public void Stop(){ if(harmony!=null){harmony.UnpatchAll(Id);harmony=null;} settings=null; }
        static void AfterHover(HoverUnitUI __instance,UnitGO __0) {
            try {
                if(settings==null||Board.Active()==null||__0==null||__0.tileGO==null||__0.tileGO.isInFogOfWar)return;
                Unit u=__0.unit; Formation f=Board.FormationOf(u);
                if(f==null||u.OwnerPlayer==null||TurnManager.humanPlayer==null||!ReferenceEquals(TurnManager.humanPlayer,u.OwnerPlayer))return;
                var title=AccessTools.Field(typeof(HoverUnitUI),"_unitName_text").GetValue(__instance) as TMP_Text;
                if(title==null)return;
                int bearing=Board.Bearing(u);
                string[] names={"N","NNE","NE","E","SE","SSE","S","SSW","SW","W","NW","NNW"};
                string front=bearing>=0&&bearing<names.Length?names[bearing]:"?";
                int strain=ModStore.Strain(u.ID);
                string extra="Front "+front+" · "+(settings.DoCohesion && ModStore.Available ? "Strain "+strain+"/100 ("+Cohesion.Name(strain)+")" : "Strain unavailable");
                if(!f.IsCommand && settings.DoCommand){
                    int superior,army;Board.CommandDistances(u,f,out superior,out army);
                    extra+=" · "+Command.Describe(superior,army,settings.CommandRules.Reach);
                }
                // Remove previous suffix if a stock hover refresh reused the title.
                int old=title.text.IndexOf("\nFront ",StringComparison.Ordinal);
                if(old>=0)title.text=title.text.Substring(0,old);
                title.text+="\n"+extra;
            } catch { /* native hover remains usable */ }
        }
    }
}
