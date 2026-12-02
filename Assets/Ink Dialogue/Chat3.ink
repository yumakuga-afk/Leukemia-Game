VAR task_id                = ""
VAR task_state             = 0
VAR has_required_items     = 0
VAR has_required_objects   = 0

-> talk

=== talk ===
Is everything alright? # speaker: Detective
Hah. About as much as it can be I suppose. # speaker: Worker Lady
What seems to be the problem? # speaker: Detective
That’s very kind of you, but I don’t really know what anyone could do about this. # speaker: Worker Lady
I was supposed to get a delivery ages ago. I’ve done just about all I can do without it and I don’t know where it could be. I really can’t afford to miss it too, so all that’s left for me to do is wait. # speaker: Worker Lady
What kind of delivery? # speaker: Rie
Just some ==energy==. # speaker: Worker Lady
You’d think with there being less of us there’d be more than enough to go around, but things are still tight as ever. # speaker: Worker Lady
Would it help any if we found the delivery? # speaker: Detective
It sure would! # speaker: Worker Lady
If only you could... # speaker: Worker Lady
We can. # speaker: Detective
We can? # speaker: Rie
I'm sure of it. # speaker: Detective
Well I'd really appreciate it. # speaker: Worker Lady
You folks do look busy, so make sure not to go too far out of your way. # speaker: Worker Lady
It'll be no trouble at all! # speaker: Detective
...
It'll be one trouble at all! # speaker: Detective
And that'd be? # speaker: Worker Lady
Introductions! # speaker: Detective
I'm the Detective, and this is Rie. # speaker: Detective
Nice to meet you. # speaker: Rie
You can call me ==Bo==. # speaker: Bo
Then, Bo, we're on the case! # speaker: Detective
~ task_state = 1
-> END
