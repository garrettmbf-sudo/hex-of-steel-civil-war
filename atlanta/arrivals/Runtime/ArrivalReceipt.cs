namespace GatesOfGeorgia {
    // The stock event debits its one execution before checking registration
    // and final placement. The actual native roster entry is the durable receipt.
    public static class ArrivalReceipt {
        public enum Outcome { Retry, Complete }
        public static bool Pending(int remaining,bool processed) =>
            (remaining==0||remaining==1)&&!processed;
        public static Outcome Reconcile(bool existsInReceivingRoster) =>
            existsInReceivingRoster?Outcome.Complete:Outcome.Retry;
        public static int Executions(Outcome outcome)=>outcome==Outcome.Complete?0:1;
        public static bool Processed(Outcome outcome)=>outcome==Outcome.Complete;
    }
}
