"""These tests use temporary fixtures only, never player files."""
import tempfile
import unittest
from hashlib import sha256
from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path
from zipfile import ZipFile
spec=spec_from_file_location("atlanta_release", Path(__file__).with_name("assemble-current.py"))
m=module_from_spec(spec)
spec.loader.exec_module(m)
class ReleaseArchive(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.path=Path(self.temp.name)
    def archive(self,name,items):
        out=self.path/name
        with ZipFile(out,"w") as z:
            for key,value in items.items():z.writestr(key,value)
        return out,sha256(out.read_bytes()).hexdigest()
    def test_overlay_keeps_unmodified_assets(self):
        pre=m.PREFIX+"/"
        a=self.archive("base.zip",{pre+"Libraries/Gates.Arrivals.dll":b"base",pre+"Graphics/portrait.png":b"art"})
        b=self.archive("patch.zip",{pre+"Libraries/Gates.Arrivals.dll":b"patched","START HERE.txt":b"old note"})
        self.assertEqual(m.merge([a,b]),{pre+"Libraries/Gates.Arrivals.dll":b"patched",pre+"Graphics/portrait.png":b"art"})
    def test_invalid_digest(self):
        p,s=self.archive("valid.zip",{m.PREFIX+"/ok":b"ok"})
        self.assertRaisesRegex(ValueError,"Verification failed",m.merge,[(p,"0"*64)])
    def test_path_breakout_rejected(self):
        p=self.archive("invalid.zip",{m.PREFIX+"/../outside":b"no"})
        self.assertRaisesRegex(ValueError,"Invalid archive path",m.merge,[p])
    def test_case_collision_rejected(self):
        p=self.archive("invalid.zip",{m.PREFIX+"/x":b"a",m.PREFIX+"/X":b"b"})
        self.assertRaisesRegex(ValueError,"Invalid archive member",m.merge,[p])
    def test_build_is_repeatable(self):
        a,b=self.path/"a.zip",self.path/"b.zip"
        m.write(a,{"three":b"three","one":b"one"},"test")
        m.write(b,{"one":b"one","three":b"three"},"test")
        self.assertEqual(a.read_bytes(),b.read_bytes())
if __name__=="__main__": unittest.main()
