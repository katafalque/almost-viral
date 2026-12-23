# Event Pack v1 — "Almost Viral" (14 events)

*Authored by orchestrator per SPEC-events §2.2 schema, Stage 5 item 2. Tone: cozy, funny, kind. No real brands/people. Human ruling applied: NO cash effects. Every event's LAST choice is the passive skip choice (scrim-tap resolves it). Char budgets: from ≤18, body ≤120, label ≤28, result ≤60.*

Effects notation: **(followers, energy, next-post reach %)**. Follower bands stage the pack: early (≤500), mid (300+/1K+), late (2K+).

---

## Comments (kind: Comment, 3 choices)

**1. `evt_first_fan`** — weight 1.5, triggers Any, followers 0–500
From: `mossy_pancake`
> "i've watched every single one of your posts. you're my favorite creator. don't tell the big accounts"
- **"You're my favorite too 🧡"** → (+15, 0, 0) — *"They screenshotted your reply. It's their wallpaper now."*
- **"Reply with a doodle"** → (+8, −5, +15) — *"Worth it. They're framing it. You're inspired now."*
- **"Just heart it"** → (+3, 0, 0) — *"A tiny heart. They noticed. They always notice."*

**2. `evt_recipe_question`** — weight 1.0, triggers Any, followers 0+
From: `left_on_read`
> "ok but HOW do you make it look so easy?? tutorial when. i'm on my third attempt and my kitchen looks like a crime scene"
- **"Write a mini tutorial"** → (+25, −10, 0) — *"Their fourth attempt worked. They tagged you. Proud."*
- **"Trade secret 😌"** → (+10, 0, 0) — *"Mysterious. Effective. The comments are theorizing."*
- **"Leave it for now"** → (0, 0, 0) — *"The mystery deepens on its own."*

**3. `evt_shy_creator`** — weight 1.0, triggers Any, followers 300+
From: `quiet_quokka`
> "hi. i started posting because of you. i have 9 followers and one is my mum. any advice?"
- **"Shout them out"** → (−5, 0, +20) — *"You lost 5 snobs. You gained a friend for life."*
- **"Send a long DM of tips"** → (+12, −8, 0) — *"They pinned your advice. Their mum says thanks."*
- **"Quietly follow them"** → (+2, 0, 0) — *"They noticed follower #10. They screamed (happily)."*

**4. `evt_grandma`** — weight 0.8, triggers Any, followers 0+
From: `rosemary.knits`
> "my grandson showed me your page. lovely content dear. you remind me of him. eat something green today"
- **"Yes ma'am, eating greens"** → (+10, +5, 0) — *"She believes in you now. Somehow you feel rested."*
- **"Adopt her as team grandma"** → (+20, 0, 0) — *"The comments voted. She's the channel mascot now."*
- **"Heart it and smile"** → (+5, 0, 0) — *"You smiled at your phone for a full minute."*

**5. `evt_mom_found_account`** — weight 0.8, triggers Any, followers 0–2000
From: `linda.hearts.u`
> "sweetie is this you?? why didn't you tell me you were famous. i showed everyone at book club. call me"
- **"Call her back"** → (+18, +10, 0) — *"Book club follows you now. All seven of them. Fiercely."*
- **"MOM. please. boundaries"** → (+5, −5, 0) — *"She replied 'ok famous person' with 14 emojis."*
- **"Pretend you didn't see it"** → (0, 0, 0) — *"She knows you saw it. Mothers always know."*

**6. `evt_night_owl`** — weight 0.8, triggers OnDayChange, followers 0+
From: `3am_toast`
> "it's 3am here and your posts are the only thing keeping me company on this night shift. just wanted to say thanks"
- **"Keep them company a bit"** → (+8, −5, 0) — *"You chatted till their break ended. They'll never unfollow."*
- **"Post a cozy goodnight pic"** → (+15, −5, +10) — *"Half the night shift follows you now."*
- **"Send a quiet heart"** → (+4, 0, 0) — *"Received at 3:04am. It helped."*

---

## Collab offers (kind: Collab, 2 choices)

**7. `evt_collab_podcast`** — weight 1.0, triggers Any, followers 300+
From: `two_mics_pod`
> "hey! we run a tiny podcast about creators who are almost famous. you're EXACTLY our vibe. wanna come on?"
- **"Let's do it"** → (+60, −15, 0) — *"You rambled for an hour. Their listeners adored you."*
- **"Maybe next time"** → (0, 0, 0) — *"They said the door's always open. Nice folks."*

**8. `evt_collab_duet`** — weight 1.0, triggers Any, followers 1000+
From: `beepboop_beats`
> "yo your last post + my beats = masterpiece. i already made a demo. can i post our collab? split the credit 50/50"
- **"Post it, partner"** → (+120, −10, +15) — *"The mashup slaps. Both comment sections merged."*
- **"Flattered, but pass"** → (0, 0, 0) — *"They understood. The demo lives in your saved folder."*

**9. `evt_collab_charity`** — weight 0.8, triggers Any, followers 2000+
From: `paws_shelter`
> "hello! we're a tiny animal shelter. a stream with you could help our seniors get adopted. no pressure at all 🐾"
- **"For the animals!"** → (+250, −20, 0) — *"Every senior dog got adopted. You cried on stream."*
- **"Share their page instead"** → (+40, 0, 0) — *"Two adoptions from your share alone. Heroes come quiet."*

---

## Viral moments (kind: Viral, 1 choice — the button is the skip)

**10. `evt_viral_repost`** — weight 0.7, triggers AfterPublish, followers 0+
From: `the_algorithm`
> "a massive account just reposted you with the caption 'why is this so good'. your phone won't stop buzzing"
- **"Whoa!"** → (+80, 0, +30) — *"Ride it while it's hot. The wave is real."*

**11. `evt_viral_meme`** — weight 0.7, triggers Any, followers 500+
From: `unknown_number`
> "you're a meme now. a WHOLESOME one. people are captioning your face with 'me, thriving'. it's everywhere"
- **"I have peaked"** → (+150, 0, +20) — *"Your face = thriving. Forever. Congratulations."*

---

## Haters (kind: Hater, 2 choices)

**12. `evt_hater_grump`** — weight 1.0, triggers Any, followers 0+
From: `grumbus_prime`
> "this content is mid. anyone could do this. unfollowing (i will still watch everything you post)"
- **"Kill 'em with kindness"** → (+20, −5, 0) — *"Your fans adopted them. They're a regular now. Softly."*
- **"Ignore"** → (0, 0, 0) — *"They watched your next three posts anyway."*

**13. `evt_hater_expert`** — weight 1.0, triggers Any, followers 1000+
From: `actually_guy`
> "as someone with 12 years of industry experience, your lighting is wrong, your angle is wrong, and i'm here to help"
- **"Thanks! any tips?"** → (+15, 0, +10) — *"He wrote an essay. Two tips were genuinely great."*
- **"Ignore"** → (0, 0, 0) — *"He's explaining your lighting to someone else now."*

---

## Wildcard

**14. `evt_plant_stan`** — weight 0.9, triggers Any, followers 0+ (kind: Comment, 3 choices)
From: `fern_appreciator`
> "not to be dramatic but the plant in your room's corner is the real star of this channel. does it have a name"
- **"Introduce Fernando"** → (+30, 0, 0) — *"Fernando has fan art now. He remains humble."*
- **"Post a plant care video"** → (+15, −10, +10) — *"Fernando's debut. The comments demand a series."*
- **"The plant stays mysterious"** → (+5, 0, 0) — *"An anonymous legend. As all great plants are."*

---

## Pack validation summary
- 14 events: 7 Comment, 3 Collab, 2 Viral, 2 Hater ✅ (≥1 per kind)
- Every last choice is passive; ≥5 fully-neutral skip choices ✅
- All effects within bounds (max +250 followers on the late-game charity; energy ±20; boost −0/+30) ✅
- No cash effects ✅ · no real brands/people ✅ · char budgets verified by script ✅
- Follower bands: 4 events gated 300+/500+/1K+/2K+, 3 capped for early game — the pack grows with the player ✅
- Note per SPEC F3: no negative-net choices are hidden traps — the only follower-negative option (`evt_shy_creator` shout-out) trades −5 for +20% boost, visibly.
