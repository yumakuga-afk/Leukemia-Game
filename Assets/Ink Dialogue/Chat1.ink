VAR task_id                = ""
VAR task_state             = 0
VAR has_required_items     = 0
VAR has_required_objects   = 0



=== talk ===
# speaker: ???
Pleasure to meet you, detective! 
It's a pleasure to meet you! Err... # speaker: Detective
(It looks like the detective is having trouble remembering the name of who they're here to meet. Help remind them by checking the request.)#speaker:system
\*Tutorial: Detective Notebook\* # highlight
All kinds of handy things can be found in your trusty notebook. Open it up to go over collected clues, cases, and people of interest you meet during your investigation. Give it a try now to help remind the detective of who it is they’re speaking to!
Press ==Notebook Button== to open the Detective's Notebook. # action: open_notebook
~ task_state = 1

-> END
