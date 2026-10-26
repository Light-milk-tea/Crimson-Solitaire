"""LZ4AK block fix used by Arknights bundles since v2.5.04.

Adapted from MooncellWiki/UnityPy and Ark-Unpacker (Kengxxiao / Harry Huang).
The game stores a swapped LZ4 token and a big-endian match offset, then standard LZ4.
"""

import lz4.block


def _extra_length(data: bytearray, pos: int, end: int) -> tuple[int, int]:
    total = 0
    while pos < end:
        value = data[pos]
        total += value
        pos += 1
        if value != 0xFF:
            break
    return total, pos


def decompress_lz4ak(compressed: bytes, uncompressed_size: int) -> bytes:
    cursor = 0
    output = 0
    fixed = bytearray(compressed)
    size = len(fixed)
    while cursor < size:
        literal_length = fixed[cursor] & 0xF
        match_length = (fixed[cursor] >> 4) & 0xF
        fixed[cursor] = (literal_length << 4) | match_length
        cursor += 1
        if literal_length == 0xF:
            extra, cursor = _extra_length(fixed, cursor, size)
            literal_length += extra
        cursor += literal_length
        output += literal_length
        if output >= uncompressed_size:
            break
        offset = (fixed[cursor] << 8) | fixed[cursor + 1]
        fixed[cursor] = offset & 0xFF
        fixed[cursor + 1] = (offset >> 8) & 0xFF
        cursor += 2
        if match_length == 0xF:
            extra, cursor = _extra_length(fixed, cursor, size)
            match_length += extra
        match_length += 4
        output += match_length
    return lz4.block.decompress(bytes(fixed), uncompressed_size=uncompressed_size)
