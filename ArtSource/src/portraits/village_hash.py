"""tiny position hash shared by the portrait edits (same as village._h)"""


def hh(x, y, s=0):
    v = (x * 73856093) ^ (y * 19349663) ^ (s * 83492791)
    return ((v >> 5) ^ (v >> 13)) & 0xFFFF
