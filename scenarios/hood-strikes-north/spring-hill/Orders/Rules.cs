using System;
using System.Collections.Generic;
using System.Globalization;

namespace HSN.Spring {
 public readonly struct Orders {
  public readonly int CP,Stock,Last,PendingRound,Sector,Scout,ReportRound,ReportKind;
  public Orders(int cp,int stock,int last,int pending,int sector,int scout,int reportRound,int reportKind){
   CP=cp;Stock=stock;Last=last;PendingRound=pending;Sector=sector;Scout=scout;ReportRound=reportRound;ReportKind=reportKind;
  }
  public static Orders Open=>new Orders(2,4,0,0,0,0,0,0);
  public bool Issue(int round,int have,int cap,bool route,out Orders next,out int delivered){
   next=this;delivered=0;
   if(CP<1||Stock<1||round<=Last||round<1||have<0||cap<=have||!route)return false;
   delivered=Math.Min(Math.Min(cap-have,Stock),2);
   next=new Orders(CP-1,Stock-delivered,round,PendingRound,Sector,Scout,ReportRound,ReportKind);
   return true;
  }
  public bool Patrol(int round,int sector,int scout,out Orders next){
   next=this;
   if(CP<1||round<=Last||round<1||round>=99||PendingRound!=0||sector<1||sector>2||scout<1||scout>10)return false;
   next=new Orders(CP-1,Stock,round,round+1,sector,scout,0,0);return true;
  }
  public bool Report(int round,int contacts,int screen,out Orders next){
   next=this;
   if(PendingRound==0||round<PendingRound||round>99)return false;
   next=new Orders(CP,Stock,Last,0,Sector,0,round,Contact(contacts,screen,Scout));return true;
  }
  public static int Contact(int contacts,int screen,int scout){
   if(screen>=scout)return 3;
   if(screen>0)return 2;
   return contacts>0?4:1;
  }
  public string Encode()=>FormattableString.Invariant($"1;{CP};{Stock};{Last};{PendingRound};{Sector};{Scout};{ReportRound};{ReportKind}");
  public static bool TryParse(string raw,out Orders p){
   p=default;if(raw==null)return false;
   var s=raw.Split(';');if(s.Length!=9||s[0]!="1")return false;
   var v=new int[8];for(int i=0;i<v.Length;i++)if(!int.TryParse(s[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out v[i]))return false;
   if(v[0]>2||v[1]>4||v[2]>99||v[3]>99||v[4]>2||v[5]>10||v[6]>99||v[7]>4)return false;
   if(v[3]>0&&(v[4]==0||v[5]==0||v[6]!=0||v[7]!=0))return false;
   if((v[6]==0)!=(v[7]==0)||v[6]>0&&v[4]==0)return false;
   p=new Orders(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7]);return true;
  }
  public static bool Route(int start,int goal,int max,Func<int,bool> legal,int size,Func<int,IEnumerable<int>> next){
   if(size<1||start<0||goal<0||start>=size||goal>=size||max<0||!legal(start)||!legal(goal))return false;
   var visited=new bool[size];visited[start]=true;var q=new Queue<(int tile,int hops)>();q.Enqueue((start,0));
   while(q.Count>0){
    var item=q.Dequeue();
    if(item.tile==goal)return true;
    if(item.hops==max)continue;
    foreach(var n in next(item.tile))if(n>=0&&n<size&&!visited[n]&&legal(n)){
     visited[n]=true;q.Enqueue((n,item.hops+1));
    }
   }return false;
  }
 }
}
