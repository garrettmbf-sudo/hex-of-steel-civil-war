namespace GatesOfGeorgia.Field;

internal static class Wagon
{
	internal static bool Connected(Map m, Unit u)
	{
		Tile tile = Board.TileOf(u);
		if (tile == null)
		{
			return false;
		}
		string park=HoodScope.Park(u.Country); if (park==null) return false;
		return Delivery.Route(tile.PosX, tile.PosY, m.SizeX, m.SizeY, delegate(int x, int y)
		{
			Tile tile2 = m.TilesTable[x, y];
			if (tile2 == null || tile2.OwnerName != u.OwnerName || tile2.IsBridgeDestroyed || (tile2.Type == "River" && !tile2.Bridge))
			{
				return 0;
			}
			if (tile2.GroundUnit != null && tile2.GroundUnit.Country != u.Country)
			{
				return 0;
			}
			return (!(tile2.CityName == park) || !(tile2.OwnerName == u.OwnerName)) ? 1 : 2;
		});
	}
}
