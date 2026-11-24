local spr = Sprite(16, 16, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "hp"
do local l = spr:newLayer(); l.name = "heart"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "block"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "sword"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "magic"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "rune"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "hone"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "parry"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "deck"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "discard"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "turn"; layers[#layers+1] = l end
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L0_F0.png" }, Point(0,0))
spr:newCel(layers[2], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L1_F0.png" }, Point(0,0))
spr:newCel(layers[3], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L2_F0.png" }, Point(0,0))
spr:newCel(layers[4], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L3_F0.png" }, Point(0,0))
spr:newCel(layers[5], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L4_F0.png" }, Point(0,0))
spr:newCel(layers[6], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L5_F0.png" }, Point(0,0))
spr:newCel(layers[7], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L6_F0.png" }, Point(0,0))
spr:newCel(layers[8], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L7_F0.png" }, Point(0,0))
spr:newCel(layers[9], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L8_F0.png" }, Point(0,0))
spr:newCel(layers[10], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L9_F0.png" }, Point(0,0))
spr:newCel(layers[11], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L10_F0.png" }, Point(0,0))
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_icons.aseprite")
spr:close()
