-- Updated: 2026-10-19
-- Version history: 2026-10-19 - Header documentation updated.
macroScript Add_morpher_channel category: "_YEOMTOOLS"
(
	if $ != undefiend and $.modifiers[#morpher] != undefiend then
	(
	newmorphes = #()

	for i = 1 to 99 while WM3_MC_HasData $.morpher i do
	(
		a = WM3_MC_GetName $.morpher i
		WM3_MC_SetValue $.morpher i 100.00
		WM3_MC_SetValue $.morpher 100 100.00
		ex = snapshot $ name:a pos: [22*i,0,0]
		append newmorphes ex
		WM3_MC_SetValue $.morpher i 00.00
	)
	global count = newmorphes.count

	WM3_MC_SetValue $.morpher 100 100.00
	snapshot $ name:"new head"	
	select $'new head'
	modPanel.addModToSelection (Morpher ()) ui:on	
	for j = 1 to count do
	(
		t = newmorphes[j]

		WM3_MC_BuildFromNode $.morpher j t
	)
)
else messageBox "Please select an object with \"Morpher\" modifier applied."
)
