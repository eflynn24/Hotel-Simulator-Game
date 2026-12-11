import { writeFileSync } from 'node:fs';
import { buildHuman } from '../src/core/human';
import { DEFAULT_PARAMS, type HumanParams } from '../src/core/params';
import { planExport, runExport } from '../src/export';
import { nodeLibrary } from './node-assets';

// Run from the Ara 3D Gen scripts directory with the CC0 asset folder and output GLB path.
const library = await nodeLibrary(process.argv[2]);
const params: HumanParams = {
  ...DEFAULT_PARAMS,
  name: 'CaretakerField',
  age: .646, height: .552, weight: .505, muscle: .52,
  hair: 'short02', hairTint: '#807065',
  skinTint: '#ead7c5', eyes: 'grey',
  eyebrows: 'eyebrow003', facialHair: 'stubble', beardColor: '#3c2c22',
  outfit: 'male_casualsuit05',
  top: 'none', bottom: 'none', shoes: 'shoes01', accessories: [],
  detail: 'medium',
  animations: false,
};
const actor = await buildHuman(library, params);
const file = await runExport(library, actor, planExport(actor, {
  mode: 'rigged', format: 'glb', clips: [], packaging: 'embedded',
  clipMesh: false, rootMotion: false, loopSuffix: false, weaponFile: 'held',
}));
writeFileSync(process.argv[3], file.data);
console.log(params.name, actor.height, file.data.length);
