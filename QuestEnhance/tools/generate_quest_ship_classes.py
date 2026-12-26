"""Build QuestEnhance's embedded ship class/country lookup.

Sources:
  - ShipCapabilities/ship_master.json (kc-web master subset): id -> type2 (ctype)
  - Kanxy Files/SHIP_COUNTRY.json: ctype -> short country code (comments stripped)
"""
import json
import re
import sys
from pathlib import Path

if len(sys.argv) != 4:
    raise SystemExit('usage: generate_quest_ship_classes.py <ship_master.json> <SHIP_COUNTRY.json> <output.json>')

ship_master_path = Path(sys.argv[1])
country_path = Path(sys.argv[2])
output_path = Path(sys.argv[3])

with ship_master_path.open(encoding='utf-8') as f:
    ships = json.load(f)

country_text = country_path.read_text(encoding='utf-8-sig')
country_text = re.sub(r'//.*', '', country_text)
country_text = re.sub(r',\s*([}\]])', r'\1', country_text)
countries = json.loads(country_text)

ship_classes = {str(s['id']): int(s['type2']) for s in ships if s.get('id', 0) > 0 and s.get('type2') is not None}
class_countries = {str(k): v for k, v in countries.items()}

output = {
    'shipClasses': ship_classes,
    'classCountries': class_countries,
}
output_path.write_text(json.dumps(output, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print('wrote', output_path, 'ships', len(ship_classes), 'classes', len(class_countries))
