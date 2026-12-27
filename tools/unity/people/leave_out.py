"""leave_out.py <people folder> <id> <vertices> <material> [<material> ...]: names parts of a base's mesh the game leaves out (BodySlim.Off), after the deltas of its <id>_slim.bytes; a base with none gets a
slim that moves nothing. The part's points stay in the mesh, so that everything that goes by their numbers holds. (V104, docs/qa/picks/tools1.txt)"""
import os
import struct
import sys


def main(root, id_, vertices, *names):
    path = os.path.join(root, id_, id_ + '_slim.bytes')
    if os.path.exists(path):
        with open(path, 'rb') as f:
            old = f.read()
        magic, count, moved = struct.unpack('<4sii', old[:12])
        if magic != b'RBS1' or count != int(vertices):
            sys.exit(f'{path} is not for a body of {vertices} vertices')
        old = old[:12 + 28 * moved]
    else:
        old = struct.pack('<4sii', b'RBS1', int(vertices), 0)
    tail = b'OFF1' + bytes([len(names)]) + b''.join(bytes([len(n)]) + n.encode('ascii') for n in names)
    with open(path + '.tmp', 'wb') as f:
        f.write(old + tail)
    os.replace(path + '.tmp', path)
    print(path, len(old + tail), 'bytes; leaves out', ', '.join(names))


if __name__ == '__main__':
    main(*sys.argv[1:])
