VAR task_id                = ""
VAR task_state             = 0
VAR has_required_items     = 0
VAR has_required_objects   = 0

-> talk

=== talk ===
I think I've learned everything I need. # speaker: Detective
Rie, I think I've figured it out! # speaker: Detective
You've cracked the case? # speaker: Rie
Not quite, but I do know where we should go next. # speaker: Detective
The Windworks are that way, meaning that whatever is stopping the delivery should be that way too. # speaker: Detective
Let's make haste! # speaker: Detective
Right! # speaker: Rie # map_flag: WindworksPathUnlocked
~ task_state = 2
-> END
