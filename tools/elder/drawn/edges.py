"""The Elder dungeons' floors' edges (their Edge, Corner and InnerCorner): the brink over nothing, a rug's border."""
from .fittings import c, drop_edge, rug

_manor = rug(c("#600f22"), c("#340810"), c("#c08c34"), c("#a83848"))
_ship = rug(c("#1c375c"), c("#0e1c34"), c("#8ca08c"), c("#4478a8"))
EDGES = {"Gothic Rug": {"Edge": _manor[1], "InnerCorner": _manor[2], "Corner": _manor[3]}, "Ghostship Rug": {"Edge": _ship[1], "InnerCorner": _ship[2], "Corner": _ship[3]}}
for _k, _r in (("Gothic Big Tile", "#6c6094"), ("Gothic Floor Slabs", "#565078"), ("Gothic Floor Slabs 2", "#565078"), ("Gothic Floor Slabs 3", "#565078"), ("SpiderDirt", "#5e4e46"), ("Spider Dirt Hole", "#3a302c"),
               ("GhostGround Dark", "#26443f"), ("GhostGround Mid", "#528078"), ("OceanFloor", "#5684a4")):
    EDGES[_k] = {"Edge": drop_edge(c(_r)), "Corner": drop_edge(c(_r), "corner"), "InnerCorner": drop_edge(c(_r), "inner")}
