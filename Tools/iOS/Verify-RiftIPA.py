"""Validate a compiled (optionally unsigned) ARM64 iPhone IPA; never rename an export to IPA."""
import argparse
import hashlib
import json
import pathlib
import plistlib
import struct
import zipfile

parser = argparse.ArgumentParser()
parser.add_argument('ipa', type=pathlib.Path)
args = parser.parse_args()
with zipfile.ZipFile(args.ipa) as archive:
    names = archive.namelist()
    infos = [n for n in names if n.startswith('Payload/') and n.count('/') == 2 and n.endswith('.app/Info.plist')]
    assert len(infos) == 1, 'Expected exactly one compiled application in Payload'
    app = infos[0].removesuffix('Info.plist')
    info = plistlib.loads(archive.read(infos[0]))
    assert info['CFBundleIdentifier'] == 'com.riftdefense.game', 'Unexpected bundle identifier'
    assert info.get('NSCameraUsageDescription'), 'Missing camera usage permission description'
    assert set(info['UISupportedInterfaceOrientations']) == {'UIInterfaceOrientationLandscapeLeft', 'UIInterfaceOrientationLandscapeRight'}
    executable = app + info['CFBundleExecutable']
    with archive.open(executable) as binary:
        magic, cpu = struct.unpack('<II', binary.read(8))
    assert magic == 0xFEEDFACF and cpu == 0x0100000C, 'Expected a compiled ARM64 Mach-O executable'
    assert any(n.startswith(app) and n.endswith('UnityFramework.framework/UnityFramework') for n in names), 'UnityFramework missing'
    assert 'arkit' in info.get('UIRequiredDeviceCapabilities', []), 'ARKit capability missing'
    assert not any(n.startswith(('Library/', 'Assets/', 'Unity-iPhone.xcodeproj/')) for n in names), 'Xcode/Unity source export is not an IPA'
print(json.dumps({'ipa': str(args.ipa.resolve()), 'bytes': args.ipa.stat().st_size, 'sha256': hashlib.file_digest(args.ipa.open('rb'), 'sha256').hexdigest(), 'bundle': info['CFBundleIdentifier'], 'version': info['CFBundleShortVersionString'], 'architecture': 'ARM64', 'cameraDescription': info['NSCameraUsageDescription'], 'signing': 'Sign/install separately with Sideloadly'}, ensure_ascii=False, indent=2))
