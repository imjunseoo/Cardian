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
do local l = spr:newLayer(); l.name = "coin"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "blank"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "quest"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "talk"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "look"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "next"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "pointer"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "side"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "page_l"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "page_r"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "pin"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "hint"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "noparry"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "gear"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "lock"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "coat"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "time"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "bag"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "whet"; layers[#layers+1] = l end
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
spr:newCel(layers[12], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L11_F0.png" }, Point(0,0))
spr:newCel(layers[13], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L12_F0.png" }, Point(0,0))
spr:newCel(layers[14], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L13_F0.png" }, Point(0,0))
spr:newCel(layers[15], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L14_F0.png" }, Point(0,0))
spr:newCel(layers[16], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L15_F0.png" }, Point(0,0))
spr:newCel(layers[17], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L16_F0.png" }, Point(0,0))
spr:newCel(layers[18], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L17_F0.png" }, Point(0,0))
spr:newCel(layers[19], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L18_F0.png" }, Point(0,0))
spr:newCel(layers[20], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L19_F0.png" }, Point(0,0))
spr:newCel(layers[21], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L20_F0.png" }, Point(0,0))
spr:newCel(layers[22], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L21_F0.png" }, Point(0,0))
spr:newCel(layers[23], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L22_F0.png" }, Point(0,0))
spr:newCel(layers[24], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L23_F0.png" }, Point(0,0))
spr:newCel(layers[25], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L24_F0.png" }, Point(0,0))
spr:newCel(layers[26], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L25_F0.png" }, Point(0,0))
spr:newCel(layers[27], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L26_F0.png" }, Point(0,0))
spr:newCel(layers[28], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L27_F0.png" }, Point(0,0))
spr:newCel(layers[29], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L28_F0.png" }, Point(0,0))
spr:newCel(layers[30], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_icons/L29_F0.png" }, Point(0,0))
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_icons.aseprite")
spr:close()
