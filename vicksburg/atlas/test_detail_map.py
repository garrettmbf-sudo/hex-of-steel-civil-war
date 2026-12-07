import copy
import unittest
from PIL import Image
import detail_map

class MapDetailTests(unittest.TestCase):
    def test_road_and_rail_remain_visually_distinct_without_painting_off_route(self):
        board={'Key':'Assaults','Cells':[{'id':i,'x':x,'y':y} for i,x,y in [('a',16,24),('b',80,24),('c',16,64),('d',80,64)]], 'RouteEdges':{'Road':[['a','b']], 'Rail':[['c','d']]}}
        original=copy.deepcopy(board)
        pic=Image.new('RGB',(100,90),(98,121,79))
        detail_map.paint_transport(pic,board,1)
        self.assertGreater(sum(pic.getpixel((48,24))),sum(pic.getpixel((48,64)))+130)
        self.assertEqual(pic.getpixel((48,86)),(98,121,79))
        self.assertEqual(board,original)

    def test_named_plain_settlement_gets_roofs_and_avoids_water(self):
        board={'Key':'Assaults','Cells':[{'id':'town','x':120,'y':90,'Label':'Bovina','Kind':'Plain'}], 'RouteEdges':{'Road':[], 'Rail':[]}}
        pic=Image.new('RGB',(240,180),(135,145,98))
        from PIL import ImageDraw
        ImageDraw.Draw(pic).rectangle((0,0,119,179),fill=(44,91,121))
        records=detail_map.paint_settlements(pic,board,1)
        self.assertGreaterEqual(records['Bovina'],8)
        self.assertEqual(pic.getpixel((110,90)),(44,91,121))
        self.assertNotEqual(pic.crop((120,65,150,115)).getextrema(),((135,135),(145,145),(98,98)))

    def test_wrong_sheet_dimensions_cannot_silently_shift_registered_art(self):
        board={'Key':'Campaign','Cells':[],'RouteEdges':{'Road':[],'Rail':[]}}
        with self.assertRaisesRegex(ValueError,'registered dimensions'):
            detail_map.enhance(board,Image.new('RGB',(100,100)),None)

if __name__=='__main__': unittest.main()
