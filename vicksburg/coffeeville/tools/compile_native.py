from pathlib import Path
import sys
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'tools'))
from toolchain import compile_net8, run, MANAGED
run(compile_net8('CoffeevilleTerrainCompiler',[ROOT/'tools/CompileTerrain.cs']),MANAGED,ROOT)
