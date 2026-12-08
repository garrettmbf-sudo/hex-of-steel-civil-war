import unittest
import numpy as np
from geometry import water_mask, curved_routes

class Waterways(unittest.TestCase):
    def test_water_cell_has_full_width_and_no_hidden_dry_center(self):
        mask=water_mask((300,300),[(130,130)],132)
        self.assertGreater(np.count_nonzero(mask[120:141,75:186]>.8),21*100)
        self.assertEqual(mask[130,130],1)
        self.assertLess(mask[25,25],.01)

    def test_adjacent_water_cells_share_a_continuous_wide_socket(self):
        mask=water_mask((350,300),[(120,130),(230,130)],132)
        self.assertTrue(np.all(mask[110:151,170:181]>.8))

    def test_road_smoothing_keeps_junctions_and_removes_duplicate_edges(self):
        edges=[((0,0),(30,30)),((30,30),(60,0)),((30,30),(60,60)),((30,30),(0,0))]
        routes=curved_routes(edges)
        self.assertEqual(len(routes),3)
        ends={p for r in routes for p in (r[0],r[-1])}
        self.assertEqual(ends,{(0,0),(30,30),(60,0),(60,60)})

    def test_degree_two_bend_is_curved_and_passes_shared_boundary_sockets(self):
        routes=curved_routes([((0,0),(40,0)),((40,0),(40,40))])
        self.assertEqual(len(routes),1)
        self.assertGreater(len(routes[0]),8)
        self.assertIn((20,0),routes[0])
        self.assertIn((40,20),routes[0])

if __name__=='__main__':unittest.main()
