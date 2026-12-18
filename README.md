# 🎮 Lt. Ahmed

> A stealth-action mobile game by [Six Path Studios](https://studio.gameverse.africa), inspired by real-world security operations and challenges in Nigeria.

![Lt. Ahmed Cover Art]([link-to-screenshot-or-art](https://img.itch.zone/aW1hZ2UvMjY3Njk4NS8xNTk1OTcyNC5wbmc=/original/ofFIAG.png))

## 📱 About the Game

**Lt. Ahmed** is a 3D, mobile-first stealth-action game built with **Unity**. The player takes on the role of Lieutenant Ahmed, a military operative sent on high-risk missions ranging from militant camp infiltrations to hostage rescues, inspired by real socio-political conflicts across the Nigerian landscape.

> 🧠 Built to entertain and educate, while exploring themes of courage, national duty, and resilience.

---

## 🚀 Features

- 🔫 Tactical stealth gameplay
- 🎯 Realistic AI enemy patrol systems
- 🕶️ Equipment & inventory system (night vision, silenced pistols, grenades)
- 📱 Mobile-optimized controls and interface
- 🎧 Dynamic sound design using **FMOD**
- 🌍 Real-world Nigerian setting and lore
- 🔐 Progressive mission unlocks and save system
- 🔄 Frequent post-launch content updates

---

## 🧱 Tech Stack

- **Engine:** Unity (URP)
- **3D Modeling:** Blender, Mixamo (custom animations)
- **Audio:** FMOD Studio
- **UI/UX:** Unity UI Toolkit
- **Version Control:** Git + Git LFS + Unity Collaborate

---

## Git LFS

This repository uses Git LFS for textures, models, audio, compiled plugins, archives and baked Unity data. Install Git LFS before working with these assets, then run:

```sh
git lfs install --local
git lfs pull
```

Tracking rules are versioned in `.gitattributes`. Unity scenes, prefabs, scripts, `.meta` files and editable YAML assets remain in ordinary Git. Commit the LFS pointers and `.gitattributes` together; the pre-push hook uploads their asset contents automatically.

## 📖 Documentation

- [Mission design and authoring](Docs/MissionDesign.md) — native scene audit, objective adapters, pilot rollout and outstanding gameplay gates.
- [Mission design matrix](Docs/MissionDesign_MissionMatrix.md) — actual per-mission goals, narrative constraints and rollout status.
- [Mission design baseline audit](Docs/MissionDesign_Audit.md) — native scene survey and before captures for all catalog entries.
- [Mission design validation](Docs/MissionDesign-validation.txt) — executed checks, failures and remaining playthrough/device gates.
- [Mission Failed UI](Docs/MissionFailedUI.txt) — shared failure overlay, mission state, retry/menu routes and validation.
- [Imported bundle shop](Docs/BundleShop.md) — bundle characters, previews, coin purchases and catalog setup.
- [Imported takedown shop](Docs/TakedownShop.md) — coin pack purchases, preview controls, catalog setup and validation.
- [Supabase economy staging setup](Docs/Economy/deployment.md) — exact database uploads, backend settings, Unity configuration and PlayFab cutover steps.
- [Daily rewards and PlayFab setup](Docs/DailyRewards.md) — rotating rewards, account wallet, server deployment and validation.
- [Body carry controls and animation sequence](Docs/BodyCarry.md) — pick up dead enemies, move with the joystick, and drop them.
- [Paired takedown setup and configuration](Tools/TAKEDOWNS.md) — enable takedowns, configure animations and camera angles, and add new types.
- [Optional break-neck takedown and validation](Docs/BreakNeckTakedown.md) — configure the break-neck option and run scene checks or automated validation.

---

## 📂 Project Structure

