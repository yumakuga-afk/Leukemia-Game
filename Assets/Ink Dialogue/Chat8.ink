VAR task_id                = ""
VAR task_state             = 0
VAR has_required_items     = 0
VAR has_required_objects   = 0

-> talk

=== talk ===
Do you see that Rie? I think we found the source of our blockage. # speaker: Detective
How could I not see!? # speaker: Rie
So Bo, do you think your delivery's in there? # speaker: Rie
It'd take a bit of lookin', but I'm sure it's gotta be one of em. # speaker: Bo
Do you want a hand? # speaker: Rie
We're always ready assist. # speaker: Detective
Ah! A little thing like this is nothing! # speaker: Bo
Besides, sweet as you all have been, you've already done more than enough. # speaker: Bo
Why, after this I bet I could have this whole place sprucened up by tomorrow! # speaker: Bo
We'll be looking forward to it! # speaker: Detective & Rie
\*Case \#3: Demo Discovery\*<br><br>Case Closed! # highlight
~ task_state = 2
-> END
