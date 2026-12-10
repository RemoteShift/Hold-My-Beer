#!/usr/bin/env python3
"""Normalize music/SFX independently using active-window RMS, with no runtime analysis.
Requires Python 3, numpy, ffmpeg, ffprobe. Run --check to audit, --apply to bake.
Targets: music -26 dBFS, SFX -24 dBFS (RMS, not peak or LUFS).
Narration is intentionally outside these folders. Music is classified by the
Background Music directory and PianoLoop.wav; other library clips are SFX.
Silent 50ms windows (40dB below the loudest window) are excluded so silence/tails
cannot boost short effects. A single gain preserves dynamics; a lookahead limiter protects unusually sharp peaks.
"""
import argparse
import concurrent.futures
import json
import math
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[2]
TARGETS = {'Music': -26.0, 'Sfx': -24.0}
import numpy as np


def group(path):
    return 'Music' if 'Background Music' in path.parts or path.name == 'PianoLoop.wav' else 'Sfx'


def decode(path):
    info = json.loads(subprocess.check_output(['ffprobe', '-v', 'error', '-show_streams', '-of', 'json', str(path)]))['streams'][0]
    rate, channels = int(info['sample_rate']), int(info['channels'])
    data = np.frombuffer(subprocess.check_output(['ffmpeg', '-v', 'error', '-i', str(path), '-f', 'f32le', '-acodec', 'pcm_f32le', '-']), dtype='<f4').copy()
    return data, rate, channels


def level(data, rate, channels):
    width = max(1, round(rate * .05)) * channels
    powers = np.array([np.mean(np.square(data[i:i + width], dtype=np.float64)) for i in range(0, len(data), width)])
    active = powers >= powers.max() * 1e-4
    if not powers.max():
        raise ValueError('Silent clip')
    rms = math.sqrt(float(powers[active].mean()))
    return 20 * math.log10(rms), 20 * math.log10(float(np.abs(data).max()))


def inspect(path):
    data, rate, channels = decode(path)
    rms, peak = level(data, rate, channels)
    return {'path': str(path.relative_to(ROOT)), 'group': group(path), 'rms_dbfs': rms, 'peak_dbfs': peak,
            'target_dbfs': TARGETS[group(path)], 'predicted_peak_dbfs': peak + TARGETS[group(path)] - rms}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    paths = sorted(p for folder in ['Assets/Audio', 'Assets/_Game/Audio'] for p in (ROOT / folder).rglob('*') if p.suffix.lower() in {'.wav', '.mp3'})
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        rows = list(pool.map(inspect, paths))
    report = ROOT / 'Tools/Audio/levels.json'
    report.write_text(json.dumps(rows, indent=2) + '\n')
    for category in TARGETS:
        selected = [r for r in rows if r['group'] == category]
        print(category, len(selected), 'RMS range', min(r['rms_dbfs'] for r in selected), max(r['rms_dbfs'] for r in selected), 'highest normalized peak', max(r['predicted_peak_dbfs'] for r in selected), flush=True)
    if args.apply:
        for row in rows:
            if abs(row['target_dbfs'] - row['rms_dbfs']) < .05 and row['peak_dbfs'] <= -2:
                continue
            path = ROOT / row['path']
            data, rate, channels = decode(path)
            sample_count = len(data)
            for iteration in range(64):
                rms, peak = level(data, rate, channels)
                data *= 10 ** ((row['target_dbfs'] - rms) / 20)
                if np.abs(data).max() > 10 ** (-2 / 20):
                    limited = subprocess.check_output(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(rate), '-ac', str(channels), '-i', '-', '-af', 'alimiter=limit=0.707945784:attack=5:release=50:level=false:latency=true', '-f', 'f32le', '-'], input=data.astype('<f4').tobytes())
                    data = np.frombuffer(limited, dtype='<f4').copy()
                rms, peak = level(data, rate, channels)
                if abs(rms - row['target_dbfs']) < .03 and peak <= -2:
                    break
            else:
                raise RuntimeError(f'Normalization did not converge: {path}')
            with tempfile.TemporaryDirectory() as tmp:
                output = Path(tmp) / path.name
                codec = ['-c:a', 'libmp3lame', '-b:a', '320k'] if path.suffix == '.mp3' else ['-c:a', 'pcm_s24le']
                subprocess.run(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(rate), '-ac', str(channels), '-i', '-', *codec, str(output)], input=data.astype('<f4').tobytes(), check=True)
                measured, out_rate, out_channels = decode(output)
                rms, peak = level(measured, out_rate, out_channels)
                if len(measured) != sample_count or out_rate != rate or out_channels != channels:
                    raise RuntimeError(f'Audio format or duration changed: {path}')
                if abs(rms - row['target_dbfs']) > .15 or peak > -1:
                    raise RuntimeError(f'Output validation failed: {path}: RMS {rms}, peak {peak}')
                path.write_bytes(output.read_bytes())
        print('Normalization complete. Run --check to verify baked files.')
    if args.check and any(abs(r['rms_dbfs'] - r['target_dbfs']) > .15 or r['peak_dbfs'] > -1 for r in rows):
        raise SystemExit('Audio levels are outside tolerance.')

if __name__ == '__main__':
    main()
