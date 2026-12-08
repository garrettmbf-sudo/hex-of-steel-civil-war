from pathlib import Path
import csv,os,sys,unittest,zlib
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
from nrbf import Document

class Release(unittest.TestCase):
    def test_engineers_and_pontoon_roster_are_carried_to_both_maps(self):
        path=Path(os.environ.get("GOG_STAGE_ROOT",Path(__file__).resolve().parents[2]/"stage"))/"The-Gates-of-Georgia"
        with (path/'CSV/Units.csv').open() as units:
            self.assertEqual(len(list(csv.DictReader(units))),47)
        self.assertEqual(len(list((path/'Maps').glob('*.sav'))),2)
        for p in (path/'Maps').glob('*.sav'):
            doc=Document(zlib.decompress(p.read_bytes(),-15))
            engineers=[u for i,u in doc.instances('Unit') if u['IsEngineers']]
            self.assertEqual(len(engineers),2)
            self.assertTrue(all(u.get('IsAmphibious') and u['IsPontoonBridge'] for u in engineers))
            self.assertTrue(doc.instances('Map')[0][1]['DisablePurchases'],
                 'Without the scoped runtime, the general store must remain closed')
            self.assertEqual(sum(t['Railroad'] for i,t in doc.instances('Tile')),211)
if __name__=='__main__':unittest.main()
