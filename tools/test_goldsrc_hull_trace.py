#!/usr/bin/env python3
"""Unit tests for the GoldSrc clipnode reference tracer."""
import importlib.util,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("goldsrc_hull_trace",ROOT/"tools"/"goldsrc_hull_trace.py")
MODULE=importlib.util.module_from_spec(spec);spec.loader.exec_module(MODULE)
class GoldSrcHullTraceTests(unittest.TestCase):
 def setUp(self): self.planes=[[0.0,0.0,1.0,0.0,2]]; self.nodes=[[0,-1,-2]]
 def test_point_contents_front_empty_back_solid(self):
  self.assertEqual(MODULE.point_contents(self.planes,self.nodes,0,[0,0,5]),-1)
  self.assertEqual(MODULE.point_contents(self.planes,self.nodes,0,[0,0,-5]),-2)
 def test_trace_empty_to_solid_hits_front_plane(self):
  r=MODULE.trace_hull(self.planes,self.nodes,0,[0,0,10],[0,0,-10])
  self.assertLess(r["fraction"],1.0); self.assertAlmostEqual(r["endpos"][2],MODULE.DIST_EPSILON,places=5)
  self.assertEqual(r["plane_normal"],[0.0,0.0,1.0]); self.assertFalse(r["startsolid"]); self.assertFalse(r["allsolid"])
 def test_trace_starting_in_solid_and_exiting(self):
  r=MODULE.trace_hull(self.planes,self.nodes,0,[0,0,-10],[0,0,10])
  self.assertTrue(r["startsolid"]); self.assertFalse(r["allsolid"]); self.assertEqual(r["fraction"],1.0)
 def test_trace_entirely_in_solid(self):
  r=MODULE.trace_hull(self.planes,self.nodes,0,[0,0,-10],[0,0,-20])
  self.assertTrue(r["startsolid"]); self.assertTrue(r["allsolid"])
 def test_trace_entirely_in_empty(self):
  r=MODULE.trace_hull(self.planes,self.nodes,0,[0,0,10],[0,0,20])
  self.assertFalse(r["startsolid"]); self.assertFalse(r["allsolid"]); self.assertEqual(r["fraction"],1.0)
 def test_union_trace_reports_earliest_model(self):
  planes=[[0,0,1,0,2],[0,0,1,5,2]]; nodes=[[0,-1,-2],[1,-1,-2]]
  r=MODULE.trace_models(planes,nodes,[(0,0),(1,1)],[0,0,10],[0,0,-10])
  self.assertEqual(r["hit_model_index"],1); self.assertLess(r["fraction"],1.0)
if __name__=="__main__":unittest.main()
