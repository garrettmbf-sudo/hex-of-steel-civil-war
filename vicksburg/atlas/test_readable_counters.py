import unittest
from PIL import Image,ImageDraw
from build_readable_counters import fit_name,font

class CounterNameTests(unittest.TestCase):
    def test_long_native_formation_name_is_readable_and_not_clipped(self):
        draw=ImageDraw.Draw(Image.new('RGBA',(512,512)))
        lines,size=fit_name(draw,'FEDERAL CAVALRY SCREEN')
        self.assertEqual(' '.join(lines),'FEDERAL CAVALRY SCREEN')
        self.assertGreaterEqual(size,30)
        self.assertEqual(len(lines),2)
        self.assertTrue(all(draw.textlength(line,font=font(size,True))<=420 for line in lines))

if __name__=='__main__':unittest.main()
