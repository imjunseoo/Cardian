"""PixelLab frames -> Cardian palette index images, WITHOUT redrawing:
- alpha >= 128 opaque, else transparent
- colour: nearest colour among `allowed` palette keys (default: every key the base sprite uses,
  so a frame cannot drift into new colours), redmean distance, no dithering
- orphan cleanup: single opaque pixels with no 4-neighbours removed
Usage from code: frames = load_job_dir(dir, allowed_keys)
CLI: python pl_import.py <job_id> <out_dir> [count]  -> downloads frames to out_dir/fNN.png"""
import glob, os, subprocess, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from px import RGB, KEYS, T, K

PAL = np.array(RGB, float)


def to_index(im, allowed=None):
    a = np.array(im.convert("RGBA"), float)
    h, w = a.shape[:2]
    out = np.full((h, w), T, np.int16)
    m = a[..., 3] >= 128
    idx = np.array([K[k] for k in (allowed or KEYS)])
    P = PAL[idx]
    px = a[m][:, :3]
    rmean = (px[:, None, 0] + P[None, :, 0]) / 2
    d = ((2 + rmean / 256) * (px[:, None, 0] - P[None, :, 0]) ** 2
         + 4 * (px[:, None, 1] - P[None, :, 1]) ** 2
         + (2 + (255 - rmean) / 256) * (px[:, None, 2] - P[None, :, 2]) ** 2)
    out[m] = idx[d.argmin(1)]
    return out


def drop_orphans(img):
    m = img >= 0
    n = np.zeros_like(m, int)
    n[1:] += m[:-1]; n[:-1] += m[1:]; n[:, 1:] += m[:, :-1]; n[:, :-1] += m[:, 1:]
    out = img.copy()
    out[m & (n == 0)] = T
    return out


def load_dir(d, allowed=None):
    files = sorted(glob.glob(os.path.join(d, "f*.png")))
    return [drop_orphans(to_index(Image.open(f), allowed)) for f in files]


def download(job, out, count):
    os.makedirs(out, exist_ok=True)
    for i in range(count):
        p = os.path.join(out, f"f{i:02d}.png")
        subprocess.run(["curl", "-s", "-o", p, f"https://api.pixellab.ai/mcp/images/{job}/download?index={i}"],
                       check=True)
    return out


if __name__ == "__main__":
    job, out = sys.argv[1], sys.argv[2]
    n = int(sys.argv[3]) if len(sys.argv) > 3 else 8
    download(job, out, n)
    print(out, len(glob.glob(os.path.join(out, "f*.png"))))
