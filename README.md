# 閾朵箣鐏捐崚-璐 / The Silver Famine-Glutton

銆婃潃鎴皷濉?2銆?Slay the Spire 2) 鐨勮嚜鍒?*瑙掕壊 Mod**锛氫紭闆呯殑鍝佸皾瀹?鈥斺€?鏈綋鏄紶璇翠腑鐨勯椁€?浠栫敤銆屽悶椋熴€嶆妸鍗＄墝鍚冩垚**楗遍**锛堟垬鏂楃粨鏉熷洖琛€锛夛紝涔熻涓鸿繖浠借椽娆蹭粯鍑?*楗ユ陡**鐨勪唬浠?锛堟瘡灞?-1 鍔涢噺銆佹垬鏂楃粨鏉?-1 鐢熷懡涓婇檺锛夛紱鍙︽湁涓€鏉＄敱銆岄摱璐ㄣ€嶆爣绛炬瀯鎴愮殑姝﹀櫒杞淬€?
褰撳墠鐗堟湰锛?*v0.7.4**銆€108 寮犲崱锛堝彲杩涙睜 91 寮狅級路 33 涓兘鍔涚墝 路 9 浠堕仐鐗?路 3 鐡惰嵂姘?路 鍥涗釜鏍稿績鏈哄埗 + 閾惰川杞?+ 浣宠偞杞?+ 楗ユ陡杞达紙璁捐绋?v5 鍏ㄩ儴钀藉湴锛?
---

## 涓€銆佸畨瑁?
1. 闇€瑕佹父鎴忔湰浣?**Slay the Spire 2**锛圫team锛宎ppid `2868840`锛夛紝骞跺凡瀹夎渚濊禆 **BaseLib**锛堝垱鎰忓伐鍧婏級銆?2. 鎶婃瀯寤轰骇鐗╃洰褰?`Glutton/`锛堝惈 `Glutton.dll`銆乣Glutton.json`銆乣Glutton.pck`锛夋暣涓鍒跺埌锛?
   ```
   <Steam 搴?/steamapps/common/Slay the Spire 2/mods/Glutton/
   ```

3. **蹇呴』浠?Steam 鍚姩娓告垙**锛堢洿鎺ヨ繍琛?exe 浼氬洜 `Steamworks initialization failed: No appID found` 鏃犳硶杩涘叆锛夈€?4. 閫変汉鐣岄潰鍑虹幇銆岄摱涔嬬伨鑽?璐銆嶅嵆瀹夎鎴愬姛锛涙棩蹇楄 `%APPDATA%\SlayTheSpire2\logs\godot.log`銆?
## 浜屻€佷粠婧愮爜鏋勫缓

鍓嶇疆锛?NET SDK 9.0銆佸彲璁块棶 NuGet锛堜緷璧?`Alchyr.Sts2.BaseLib`銆乣BSchneppe.StS2.PckPacker`銆乣Godot.NET.Sdk`锛夈€?
```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug
```

鏋勫缓鍚庝細鑷姩鍋氫袱浠朵簨锛?- 缂栬瘧 + 鎵撳寘 `Glutton.pck`锛堢敱 PckPacker 鍦ㄦ瀯寤烘湡瀹屾垚锛?*涓嶉渶瑕佸畨瑁?Godot 缂栬緫鍣?*锛夛紱
- 鎶?`dll/json/pck` 鍚屾鍒?`_deploy/Glutton/` 涓庢父鎴?`mods/Glutton/`銆?
娓告垙姝ｅ湪杩愯鏃?`Glutton.dll` 浼氳鍗犵敤锛屽彲鍔犲紑鍏宠烦杩囨姇閫掞細

```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug -p:GluttonDeployToGame=false
```

## 涓夈€佽嚜妫€鑴氭湰锛坄tools/`锛?
| 鑴氭湰 | 浣滅敤 |
|---|---|
| `check_glutton_pool.py` | 鍗℃睜妗ｄ綅妫€鏌ワ細姣忕被鍨嬪彲鐢紙鏅€?缃曡/绋€鏈夛級鏁伴噺鏄惁澶熷晢搴楀彇鐗岋紝涓嶈冻浼?`exit 1` |
| `check_glutton_card_vars.py` | 鍗￠潰鎻忚堪鍗犱綅绗︿笌 `DynamicVar` 鍙屽悜姣斿锛岄槻姝€屾弿杩伴噷鐨勬暟瀛楀拰浠ｇ爜閲岀殑鏁板€间笉鍚屾簮銆?|
| `check_glutton_assets.py` | 鍗″浘/鍥炬爣璧勬簮涓庡崱绫?slug 涓€鑷存€ф鏌?|
| `gen_glutton_art.py` | 鐢熸垚鍗犱綅鍥撅紙姝ｅ紡缇庢湳鎺ュ叆鍓嶇殑鍗犱綅锛?|

## 鍥涖€佹父鎴忓唴鎺у埗鍙?
瑁呬簡 mod 鍗宠嚜鍔ㄥ紑鍚帶鍒跺彴锛坄ModManager.IsRunningModded()` 浼氭墦寮€杩欎竴寮€鍏筹級锛屾寜閿?`` ` ``/`*`/`'`銆?
鍗＄墝鐨?ID 甯?mod 鍓嶇紑锛?*蹇呴』鍐欏叏**锛?
```
card GLUTTON-SILVER_WALTZ      # 鐢熸垚鍒版垬鏂椾腑鐨勬墜鐗?card GLUTTON-TASTE DECK        # 鐩存帴杩涚墝缁?power GLUTTON-SATED_POWER 5 0  # 0 = 鐜╁鑷繁
```

瀹屾暣鐨?43 寮犲崱涓?10 涓兘鍔涚殑鍛戒护琛ㄣ€佷互鍙婁節涓満鍒舵祴璇曞墽鏈紝瑙佺鏈変粨搴撶殑
`docs/鎺у埗鍙版寚浠ら€熸煡.md`銆?
## 浜斻€佷粨搴撶粨鏋?
```
src/Glutton/        Mod 婧愮爜锛圕#锛夈€佹湰鍦板寲 JSON銆佸崰浣嶇編鏈€乧sproj 涓?manifest
tools/              鏋勫缓鏈?鎻愪氦鍓嶇殑鑷涓庣敓鎴愯剼鏈?docs/鏇存柊鏃ュ織.md     姣忎釜鐗堟湰鐨勫彉鏇淬€佹牴鍥犱笌宸茬煡鏈畬鎴愰」
docs/浠撳簱缁撴瀯璇存槑.md  宸ヤ綔鎴愭灉浠撳簱涓庣鏈変氦娴佽祫鏂欎粨搴撶殑鍒嗙瑙勫垯
```

璁捐绋裤€侀渶姹傛枃妗ｃ€佺編鏈笌鍐呭瑙勫垝娓呭崟銆丄PI 閫熸煡绛?*浜ゆ祦璧勬枡涓嶅湪鏈粨搴?*锛?鏀惧湪鏈湴绉佹湁浠撳簱 `private/`锛堝惈 `docs/`銆乣璁捐鎺㈣闃舵/`銆乣debug/`锛夛紝涓嶆帹閫併€?
## 鍏€佸凡鐭ユ湭瀹屾垚

- 鍗＄墝锛氳璁＄鍏?91 寮狅紝褰撳墠瀹炶 43 寮狅紙閾惰川杞?22/22 宸插畬鎴愶紝鍏朵綑鎸夌増鏈ˉ锛夈€?- 閬楃墿锛氬疄瑁?1 浠讹紙璁捐绋?4 浠?+ 鏂板鑽夋 6 浠讹級銆?- 鑽按锛? 鐡讹紙鑽夋 3 鐡跺緟鍋氾級銆?- 缇庢湳锛氬叏閮ㄤ负绾壊鍗犱綅鍥撅紱瑙掕壊涓?`PlaceholderCharacterModel`锛屾棤 Spine 鍔ㄧ敾锛岄€変汉鍥炬爣澶嶇敤閾佺敳鎴樺＋銆?- 璇嶆潯锛氥€岄ケ椋熴€嶃€岄ゥ娑搞€嶇殑鎮仠璇存槑鏈帴锛堢幇鍦ㄥ彧鑳界湅鏍囩鍚嶏級銆?