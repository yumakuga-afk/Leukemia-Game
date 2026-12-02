VAR task_id                = ""
VAR task_state             = 0
VAR has_required_items     = 0
VAR has_required_objects   = 0

-> talk

=== talk ===
{ task_state >= 1:
    We should head to ==Outpost 6== on the opposite side of town, Detective! # speaker: Rie
    -> END
}
Rie! It's a pleasure to meet you Rie! # speaker: Detective
Assistant researcher Rie reporting for duty!. # speaker: Rie
Sorry I’m late! What a delay, huh? # speaker: Detective
Detective, you’re not from around here are you? # speaker: Rie
Sorry, no. I'm not from around here. # speaker: Detective
That explains it. Any local would know how to work around the VTS. # speaker: Rie
Work around? # speaker: Detective
The VTS always has something going on. If it actually managed to get you where you were going by the posted time it’d be nothing short of a miracle. # speaker: Rie
An hour’s a bit much, even for it. # speaker: Rie
\*Observation added to Detective Notebook: Routine Delays.\* # highlight
Whenever something that might be important to the case comes up, the detective will make a memo in the Detective’s Notebook. Remember to check it! An observation might not seem helpful at the moment, but who knows when it can come around to crack the case!
I’m sure a detective like yourself is busy enough without having to listen to me complain about the old VTS. # speaker: Rie
Well…That’s the thing. # speaker: Detective
I was hoping you would have had the work for me. # speaker: Detective
Well \*I\* was told to accompany you. # speaker: Rie
...
......
............
\*Observation added to Detective Notebook: Incompetent Management.\* # highlight
Right, okay. Did someone you know give you that order? # speaker: Detective
My superior officer. # speaker: Rie
She should be at ==Outpost 6==, which just so happens to be on the opposite side of town # speaker: Rie
Then that’s who we’re looking for! # speaker: Detective # action: open_notebook
~ task_state = 1
-> END
