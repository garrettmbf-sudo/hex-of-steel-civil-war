public static class NativeOrderTile {
 // Engine 8.5 classifies types Road and Bridge as enum PLAIN at runtime.
 // A bridge or abstract railroad tile is not a road relay.
 public static bool IsPike(Tile t)=>t!=null&&t.Type=="Road"&&!t.Bridge&&!t.IsBridgeDestroyed;
 public static bool Relay(Tile t)=>IsPike(t)&&t.CityName==HSN.Spring.WagonReturn.ExitName
  &&t.PosX==HSN.Spring.WagonReturn.ExitX&&t.PosY==HSN.Spring.WagonReturn.ExitY;
}
