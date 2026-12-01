from lib import *

# two telescopic sections stowed in the bay under the hatch (V1 layout, recoloured)


def objects():
    body = obj('Body')
    bm = bmesh.new()
    rcyl(bm, AX((0, 0, 0.02)), 0.03, 0.40, 10, GRY, 0.006, 1)
    for sx in (-1, 1):
        rbox(bm, T((sx * 0.165, 0, LADDER_UPPER / 2)), (0.04, 0.07, LADDER_UPPER), YEL, 0.012, 2)
    for k in range(4):
        rbox(bm, T((0, 0, 0.12 + 0.2 * k)), (0.33, 0.085, 0.022), DRK, 0.006, 1)
    W = T(LADDER_HINGE + Vector((0, LADDER_UPPER, 0))) @ frame(-Y, X)
    ladder = add_obj('Ladder', make_mesh(bm, 'Ladder'), W, body)
    bm = bmesh.new()
    for sx in (-1, 1):
        rbox(bm, T((sx * 0.125, 0, LADDER_LOWER / 2)), (0.035, 0.05, LADDER_LOWER), YEL, 0.01, 2)
        rbox(bm, T((sx * 0.125, 0, LADDER_LOWER - 0.01)), (0.09, 0.12, 0.04), DRK, 0.012, 2)
    for k in range(4):
        rbox(bm, T((0, 0, 0.10 + 0.2 * k)), (0.25, 0.07, 0.02), DRK, 0.005, 1)
    add_obj('LadderLower', make_mesh(bm, 'LadderLower'), W @ T((0, -LADDER_BACK, LADDER_NEST)), ladder)
