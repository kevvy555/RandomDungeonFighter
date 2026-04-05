## Overview

I currently have a game where i have a character/monster system, they have multiple body parts graphically, left/right foot, head and shoulders, arms, which are all animated. Hits are very basic at the moment, just causing damage form a weapon. I want to enhance this functionality to create a realistic body damage combat system, here is a list of the requirements i want.

## Body Parts

Head, ears, nose, eyes, brain  
Torso: Heart, lungs, liver, kidneys, stomach,  
Leg: upper leg, lower leg  
Foot:, ankle, toes, heal  
Arm: upper arm, lower arm, hand, fingers  
WholeBody: Blood

Each bodypart should be made up of several parts: Bone, skin, flesh but like a brain is just flesh, an arm is skin, flesh and bone, organs are just flesh.

## Blood

Each body wil contain a certain amount of blood, the bigger the character, the more blood.

Blood can be different colours.

Blood can have different characters istics, like acid blood or normal blood.

When a player/monster has a wound inflicted, they will bleed a varying amount depending on how much damage was caused. So a small amount of damage, no bleed, just a scratch, medium damage, a cut, bleeds some, large damage, bleeds a lot. Different body parts will also scale bleeding, a leg can bleed a lot fast, a finger, no matter the damage will bleed only a small amount.

When the character has bled a certain amount of blood, they will die. As the blood gets lower it will affect their speed and strength.

## Armour

A body will be able to have armour applied to it, but we can make this a full system for wearing any item as even things like a cloak or a ring will provide minimal protection. The following items will be able to have items attached.

Head, ears, nose, eyes  
Torso  
Leg: upper leg, lower leg  
Foot:, ankle, toes, heal  
Arm: upper arm, lower arm, hand, fingers

You will be able to add multiple layers to different parts of the body.

The ones below will allow 3 layers of item.

Head, Torso, upper leg, lower leg, ankle, upper arm, lower arm, hand

The ones below will have multiple items to be added:

Fingers, Toes

The one belwo will only allow a single layer.

Ears, nose, eyes

But you will also be able to fit pieces to full parts which would cover several areas, these can also have multiple layers which could combine with the more individual parts:

Head, Torso, Left Leg, Right Leg, Left Hand, Right Hand, Left Foot, Right Foot.

Some Examples:

Head: Cloth head cover - Covers all head, not eyes or nose, minimal protection.  
Metal Helmet, covers all head parts, not eyes, heavy protection.

Arm: Cloth sleeve - covers whole arm, minimal protection.  
Leather brace - medium protection, covers lower arm.  
Metal Arm Armour - Cover whole arm, heavy protection.

Hand: Ring on each finger, minimal protection.  
Leather glove, covers fingers and hand - medium protection.  
Metal Hand Armour - Cover whole arm, heavy protection.

## Weight

Every item, like every other item in the world has an assigned weight.

## Size

Like any other part in the world, each part has a size, length, width, height.

## Material

Each item will be made from a world material and this will determine how much protection it has, which will be based off surface hardness and density.

Only specific processed material will be able to be used for making items.

## Player Attack Monster Attack

When a player attacks a monster the attack will result in damage to the body or armour.

A player will be trying to click the part on the body they want to hit, it may be the head high up, lower down for the torso or near the floor for the legs/ feet. As this is a top down view then it will be difficult to target exact places.

Head and shoulders, will randomly hit any part of the top of the body.

Arms - Any hit on the arms will result in a random hit on any middlepart of the body.

Feet, if the feet are hit then random damage to the lower half, legs/feet etc.

## Monster Attack Player

This can be more tactical and target any part of the player body.

When the monster starts an attack, if they successly hit the player then a random part of the body will be chosen to cause damage. Different parts of the body will result in a different chance of been damaged, fingers low chance, torso high chance. Areas like the head will have a second choice, did it hit just the skull or did it go deep enough to damage the brain. Same for torso, was it just a felsh wound, low damage, or did it go deep, hit the heart or the lungs etc. For limbs that contain bones, was it a flesh wound or did it break the bone.

## Injury

Different parts been injured will cause different effects:

Ears - partial loss of awareness  
nose - partial loss of awareness  
Not all eyes - Hit Accuracy Reduced  
All eyes - Hit Accuracy, severly reduced  
brain - immediate death  
Heart - death in 5 seconds  
Some lungs - Strength and speed significant reduction  
All lungs - Death in 30 seconds  
liver - Lingering death in days  
kidneys - Lingering death in days  
stomach - Lingering death in days  
upper leg injured - Reduced speed, accuracy, strength  
upper leg lost - unable to walk, speed severly reduced, accuracy, strength reduced, bleed out in 2 minutes  
lower leg lost - unable to walk, speed severly reduced, accuracy, strength reduced, bleed out in 5 minutes  
lower leg injured - Reduced speed, accuracy, strength  
ankle - Reduced speed  
toes - Reduced speed  
heal - Reduced speed  
upper arm injured - Reduced accuracy, strength, attack speed  
upper arm lost - drops weapon if held, bleed out in 5 minutes  
lower arm injured - Reduced accuracy, strength, attack speed  
hand  
fingers

## Death

Death will be caused by the following:

Brain Damage  
Loss of head  
Too much blood loss due to wounds  
Heart damage  
Multiple organ damage causing trauma death.
