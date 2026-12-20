#!/bin/bash
# Makes the story's custom motions with Meshy text-to-motion and plays each on Bilal's rig.
# Clips retarget to the whole cast in Unity (Humanoid). Output: SourceArt/Meshy/Anim/Motions/<Name>/
cd "$(dirname "$0")/.."
RIG=$(cat SourceArt/Meshy/Bilal/rig_task_id.txt)
run() {  # name, seconds, prompt
  local N="$1" S="$2" P="$3" id
  local D="SourceArt/Meshy/Anim/Motions/$N"; mkdir -p "$D"
  meshy text-to-motion create --prompt "$P" --duration "$S" --operation-id "motion-$N" --wait --timeout 2400 --format json > "$D/motion.log" 2>&1
  id=$(meshy operations show "motion-$N" --format json | python -c "import sys,json;print(json.load(sys.stdin)['result']['operation']['task_id'] or '')")
  [ -z "$id" ] && { echo "$N motion failed"; return; }
  meshy animations create --rig-task-id "$RIG" --motion-task-id "$id" --operation-id "anim-$N" --wait --timeout 2400 -o "$D" --format json > "$D/anim.log" 2>&1
  echo "$N: $(ls "$D" | tr '\n' ' ')"
}
run HandsUp 4 "A frightened man slowly raises both hands up in surrender, palms open, trembling, and takes a small step back" &
run ButtonShirt 6 "A man stands and buttons his shirt from top to bottom with both hands, looking down at the buttons" &
run PourChai 6 "A woman bends slightly and pours tea from a teapot in her right hand into a cup on a low table, then straightens up" &
run KickStart 7 "A man stands beside a motorcycle and stamps down hard with his right foot on the kick-starter three times, frustrated, then smiles" &
run RideBike 6 "A man sits riding a motorcycle, both hands gripping the handlebars, leaning slightly forward, gentle body sway" &
run GiveEnvelope 5 "A seated man at a desk slides an envelope forward across the desk with his right hand, then leans back" &
run TakeEnvelope 6 "A man standing reaches forward with both hands, takes an envelope, holds it to his chest and smiles shyly" &
run AimPistol 6 "A nervous young man points a pistol forward with his right arm extended, hand shaking, glancing left and right" &
wait
run KneelCry 9 "A man drops to his knees, covers his face with both hands and cries, shoulders shaking, rocking forward" &
run HandOver 5 "A frightened man holds out an envelope and a phone with both hands toward someone in front of him, head bowed" &
run WaitAnxious 9 "A woman sits on a chair waiting anxiously, looks at a phone in her hands, then looks up toward the door" &
run SanaLaugh 4 "A woman stands with arms crossed and laughs, covering her mouth with one hand" &
run RidePillion 6 "A man sits on the back seat of a motorcycle, left hand holding the rider's shoulder, looking around nervously" &
wait
