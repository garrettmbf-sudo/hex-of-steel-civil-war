namespace HSN.Spring {
 public static class DispatchPalette {
  public const int Frame=0x252C29, Gold=0xB49B66, PaleGold=0xE7CEA0;
  public const int Parchment=0xF3E9D1, Ink=0x302D25, Muted=0x5B5141;
  public const int Ledger=0xE8DABD, Ready=0xDFE5D3, Hover=0xEBEDDC, Dormant=0xECE0C7;
  public const int Green=0x414F3C, Rust=0x7F4F39;
  public const int Width=384, HeaderHeight=44, BodyTop=119, Left=16;
  public const int FirstRow=42, RowPitch=34, RowHeight=29, ReportHeight=53, ReplacementHeight=63, Footer=17;
  public static int ReportY(bool train)=>FirstRow+RowPitch*(train?4:3)+5;
  public static int ReplacementY(bool train)=>ReportY(train)+ReportHeight+7;
  public static int BodyHeight(bool train)=>ReplacementY(train)+ReplacementHeight+Footer;
 }
}
