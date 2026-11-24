local spr = Sprite(24, 34, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_panel_inventory/L0_F0.png" }, Point(0,0))
do local s = spr:newSlice(Rectangle(0,0,24,34)); s.name = "panel"
  s.center = Rectangle(6,24,12,4)
end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_panel_inventory.aseprite")
spr:close()
