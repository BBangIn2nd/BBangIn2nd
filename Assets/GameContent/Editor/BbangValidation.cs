#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class BbangValidation {
    private const string Key = "Bbang.IntegrationValidation";
    private static int _stage, _served, _checks, _beforeMoney;
    private static double _ready, _deadline;
    private static float _prepTime;
    private static string _error;
    private static bool _exitWhenStopped;
    private static GameManager _manager;
    private static MenuSO _menu;
    private static N_CustomerInteract _customer;
    static BbangValidation() {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }
    [MenuItem("이상한 손님들/검증/전체 연결 실행")]
    public static void Run() {
        try {
            // Validate the authored game; rerunning setup here could hide broken
            // assignments or overwrite content the team intentionally edited.
            if (Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings") == null)
                throw new InvalidOperationException("게임 진행 설정이 없습니다. 프로젝트 연결을 먼저 실행해 주세요.");
            int count = FoodDataValidation.Run() + DaytimeValidation.Run();
            CustomerDataValidation.Run();
            var cfg = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            Check(cfg != null && cfg.debtAmount == 50000 && cfg.customersPerNight == 12, "사용자 확정 빚/손님 수");
            Check(cfg.items.All(i=>i!=null) && cfg.items.Select(i=>i.itemID).Distinct().Count()==cfg.items.Length,"저장용 고유 재료 ID");
            Check(cfg.menus.All(m=>m.TryGetIngredients(out var recipe) && recipe.Keys.All(i=>cfg.items.Contains(i))),"모든 레시피 재료가 공용 목록에 존재");
            Check(cfg.customers.customers.All(e=>e.customer!=null && e.customer.sprite!=null),"손님 2D 그림 연결");
            foreach (string scene in new[]{BbangProjectSetup.DayScene,BbangProjectSetup.NightScene}) {
                EditorSceneManager.OpenScene(scene);
                foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
                    foreach(var node in root.GetComponentsInChildren<Transform>(true))
                        Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject)==0,"Missing script: " + node.name);
            }
            Debug.Log($"BBANG_EDIT_CHECKS: {count + _checks} plus customer assertions passed");
            SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene(BbangProjectSetup.DayScene);
            EditorApplication.EnterPlaymode();
        } catch(Exception e) { Debug.LogException(e); Finish(false,e.ToString()); }
    }
    private static void OnPlayMode(PlayModeStateChange state) {
        if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false)) {
            _stage=0; _served=0; _checks=0; _error=null; _ready=EditorApplication.timeSinceStartup+2; _deadline=_ready+240;
            GameManager.ValidationSavePath=Path.GetFullPath("Logs/validation-save.json");
        }
        if(state == PlayModeStateChange.EnteredEditMode && _exitWhenStopped) EditorApplication.Exit(_error==null ? 0 : 1);
    }
    private static void OnLog(string condition,string stack,LogType type) {
        if(SessionState.GetBool(Key,false) && EditorApplication.isPlaying && (type==LogType.Exception || type==LogType.Error || type==LogType.Assert))
            _error = condition + "\n" + stack;
    }
    private static void Tick() {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup<_ready) return;
        try {
            if(_error!=null) throw new Exception(_error);
            if(EditorApplication.timeSinceStartup>_deadline) throw new TimeoutException("Validation stage " + _stage);
            _manager=GameManager.Instance;
            if(_manager==null) return;
            switch(_stage) {
                case 0:
                    Capture("01-title");
                    Check(!_manager.IsGameStarted,"계약 전 시작 정지");
                    _manager.NewCampaign(); Advance(1,2); break;
                case 1:
                    if(_manager.IsTransitioning || SceneManager.GetActiveScene().name!=_manager.Settings.dayScene) return;
                    Check(_manager.Date==1 && _manager.Phase==DailyPhase.Exploration,"새 게임 첫날 탐험");
                    var player=Object.FindFirstObjectByType<Player>();
                    Check(player!=null && player.GetComponent<Rigidbody2D>()!=null,"낮 2D 플레이어");
                    Check(player.InventoryCompo.CurrentMoney==_manager.Inventory.CurrentMoney,"낮 공유 지갑");
                    var resource=Object.FindObjectsByType<NormalItem>(FindObjectsSortMode.None).FirstOrDefault(i=>_manager.Settings.items.Contains(i.ItemData));
                    Check(resource!=null,"기존 맵 재료 스폰");
                    Check(resource.Collect(player.InventoryCompo),"낮 재료 채집 실제 가방 유입");
                    Check(_manager.Inventory.InventoryDict.Count>0,"가방 재료 보유");
                    Capture("02-day");
                    _manager.EnterPreparation(); Advance(2,2); break;
                case 2:
                    if(_manager.IsTransitioning || SceneManager.GetActiveScene().name!=_manager.Settings.restaurantScene) return;
                    Check(_manager.Phase==DailyPhase.Preparation,"귀가후 무제한 오후");
                    Check(_manager.Inventory.InventoryDict.Count==0 && _manager.Inventory.StorageDict.Count>0,"가방을 창고에 이동");
                    Check(Object.FindFirstObjectByType<N_Player>()?.GetComponent<CharacterController>()!=null,"밤 3D 물리 플레이어");
                    Check(!Object.FindFirstObjectByType<N_CustomerManager>().IsServiceRunning,"준비 중 손님 영업 정지");
                    _prepTime=_manager.GameTime; Capture("03-preparation"); Advance(3,2); break;
                case 3:
                    Check(_manager.GameTime==_prepTime,"오후에는 시간 흐르지 않음");
                    foreach(var item in _manager.Settings.items) _manager.Inventory.GiveBackIngredient(item,50);
                    // Deterministic ordinary service; encounter combat is covered separately by its existing mechanics.
                    foreach(var entry in _manager.Settings.customers.customers) { entry.customer.overrideTroublemakerChance=true; entry.customer.troublemakerChance=0; }
                    _manager.StartService();
                    int repairDay=_manager.Settings.repairStartDay;
                    _manager.Settings.repairStartDay=1;
                    int balance=_manager.Inventory.CurrentMoney;
                    _manager.DamageRestaurant(20);
                    Check(_manager.RestaurantCondition==_manager.MaxRestaurantCondition-20,"진상 손상은 식당 상태만 감소");
                    _manager.Inventory.CurrentMoney=0;
                    Check(!_manager.RepairRestaurant() && _manager.RestaurantCondition==80,"빈 지갑에서 무료 수리 없음");
                    _manager.Inventory.CurrentMoney=25;
                    Check(_manager.RepairRestaurant() && _manager.RestaurantCondition==85 && _manager.Inventory.CurrentMoney==0,"보유금만큼 부분 수리와 실제 비용");
                    _manager.Inventory.CurrentMoney=balance-25;
                    Check(_manager.RepairRestaurant() && _manager.RestaurantCondition==100 && _manager.Inventory.CurrentMoney==balance-100,"전체 수리와 비용 합산");
                    _manager.DamageRestaurant(10);
                    _manager.Settings.repairStartDay=repairDay;
                    _beforeMoney=_manager.Inventory.CurrentMoney; Advance(4,1); break;
                case 4:
                    if(_manager.Phase==DailyPhase.Results) { Advance(7,1); break; }
                    var service=Object.FindFirstObjectByType<N_CustomerManager>();
                    _customer=service.CurrentCustomer;
                    if(_customer==null || !_customer.CanInteract || _customer.IsSpeaking) return;
                    if (_served == 0) Capture("04-order");
                    _menu=_customer.RequestedMenu;
                    Check(_menu!=null && _menu.TryGetIngredients(out _),"SO 주문과 레시피 연결");
                    var nightPlayer=Object.FindFirstObjectByType<N_Player>();
                    var hold=nightPlayer.GetModule<N_HoldModule>();
                    _menu.TryGetIngredients(out var needed);
                    foreach(var pair in needed) for(int i=0;i<pair.Value;i++) {
                        Check(_manager.Inventory.TryTakeIngredient(pair.Key),"창고 실제 재료 소모");
                        Check(hold.TryHoldItem(pair.Key),"기존 머리 위 재료 운반");
                    }
                    Object.FindFirstObjectByType<N_CookBox>().Interact(nightPlayer);
                    Advance(5,Mathf.Max(.2f,_menu.cookingSeconds+.2f)); break;
                case 5:
                    var cook=Object.FindFirstObjectByType<N_CookBox>();
                    var owner=Object.FindFirstObjectByType<N_Player>();
                    if(owner.GetModule<N_HoldModule>().HoldingMenu==null) cook.Interact(owner);
                    Check(owner.GetModule<N_HoldModule>().HoldingMenu==_menu,"냄비 완성 음식 회수");
                    _customer.Interact(owner);
                    _served++;
                    Check(_manager.Inventory.CurrentMoney>_beforeMoney,"정상 음식 지갑 지급");
                    _beforeMoney=_manager.Inventory.CurrentMoney;
                    if(_served==1) Capture("04-service");
                    Advance(4,.5f); break;
                case 7:
                    Check(_served==12 && _manager.TodayServed==12,"12명 영업 자동 정산");
                    Check(_manager.TodayRevenue>0,"당일 매출 기록");
                    Capture("05-results");
                    Check(_manager.SaveCampaign() && File.Exists(_manager.SavePath),"정산 디스크 저장");
                    _manager.StartNextDay(); Advance(8,2); break;
                case 8:
                    if(_manager.IsTransitioning) return;
                    Check(_manager.Date==2 && _manager.Phase==DailyPhase.Exploration,"다음날 낮 순환");
                    Check(_manager.Inventory.CurrentMoney==_beforeMoney,"장면왕복 지갑 보존");
                    _manager.Inventory.CurrentMoney=0;
                    Check(_manager.ContinueCampaign(),"저장 이어하기"); Advance(9,2); break;
                case 9:
                    if(_manager.IsTransitioning) return;
                    Check(_manager.Date==2 && _manager.Inventory.CurrentMoney==_beforeMoney,"저장 상태 복구");
                    Check(_manager.RestaurantCondition==90,"식당 손상이 다음 날 저장 복원됨");
                    _manager.Inventory.AddItem(_manager.Settings.items[0]);
                    int savedMoney=_manager.Inventory.CurrentMoney, storedCount=_manager.Inventory.GetIngredientCount(_manager.Settings.items[1]);
                    _manager.Inventory.ClearBag();
                    Check(_manager.Inventory.CurrentMoney==savedMoney && _manager.Inventory.GetIngredientCount(_manager.Settings.items[1])==storedCount,"가방 손실 범위");
                    _manager.EnterPreparation(); Advance(10,2); break;
                case 10:
                    if(_manager.IsTransitioning) return;
                    _manager.ResumeGame();
                    _manager.Settings.repairStartDay=1;
                    _manager.StartService();
                    _manager.DamageRestaurant(int.MaxValue);
                    Check(_manager.Phase==DailyPhase.Results && _manager.RestaurantCondition==0,"식당 파손은 정산으로 종료하며 별도 엔딩 없음");
                    _manager.Settings.repairStartDay=3;
                    _manager.StartNextDay(); Advance(12,2); break;
                case 12:
                    if (_manager.IsTransitioning) return;
                    _manager.Inventory.CurrentMoney=0;
                    _manager.EnterPreparation(); Advance(13,2); break;
                case 13:
                    if (_manager.IsTransitioning) return;
                    Check(_manager.Phase==DailyPhase.Preparation && !_manager.RepairRestaurant(),"파손 후 돈 없이 귀가한 상태");
                    _manager.StartService();
                    Check(_manager.Phase==DailyPhase.Preparation,"파손 상태 영업 차단");
                    Check(_manager.SkipServiceForRepairs(),"수리비가 없으면 휴업해 탐험으로 복귀 가능");
                    Advance(14,2); break;
                case 14:
                    if (_manager.IsTransitioning) return;
                    Check(_manager.Date==4 && _manager.Phase==DailyPhase.Exploration && _manager.RestaurantCondition==0,"휴업 다음날에도 돈 마련과 복구 가능");
                    _manager.EnterPreparation(); Advance(15,2); break;
                case 15:
                    if (_manager.IsTransitioning) return;
                    _manager.Inventory.CurrentMoney=500;
                    Check(_manager.RepairRestaurant() && _manager.RestaurantCondition==100 && _manager.Inventory.CurrentMoney==0,"파손 후 비용을 지불해 복구 가능");
                    _manager.Inventory.CurrentMoney=50000;
                    _manager.RepayDebt(50000);
                    Check(_manager.DebtRemaining==0 && _manager.Phase==DailyPhase.Ending,"빚 상환 단일 엔딩");
                    Check(_manager.Inventory.CurrentMoney==0,"상환금 실제 지갑 차감");
                    Capture("06-ending"); Advance(11,1); break;
                case 11: Finish(true,$"{_checks} play mode checks, 12 full cooked orders, four-day loop, repairs/recovery, save/load and ending passed"); break;
            }
        } catch(Exception e) { Finish(false,e.ToString()); }
    }
    private static void Advance(int stage,double wait) { _stage=stage; _ready=EditorApplication.timeSinceStartup+wait; Debug.Log("BBANG_SMOKE_STAGE " + stage); }
    private static void Check(bool condition,string message) { if(!condition) throw new Exception("CHECK FAILED: " + message); _checks++; }
    private static void Capture(string name) {
        Directory.CreateDirectory("Logs/Captures");
        var camera = Camera.allCameras.FirstOrDefault(c => c.targetTexture == null && !c.name.Contains("Minimap"));
        if (camera == null) return;
        var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var texture = RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        try {
            camera.targetTexture = texture;
            foreach(var canvas in overlays) { canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=camera.nearClipPlane+1f; }
            Canvas.ForceUpdateCanvases();
            camera.Render(); RenderTexture.active=texture;
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1440,900),0,0); image.Apply();
            File.WriteAllBytes("Logs/Captures/"+name+".png",image.EncodeToPNG()); Object.DestroyImmediate(image);
        } finally {
            foreach(var canvas in overlays) { if(canvas==null) continue; canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null; }
            camera.targetTexture=previousTarget; RenderTexture.active=previousActive; RenderTexture.ReleaseTemporary(texture);
            Canvas.ForceUpdateCanvases();
        }
    }
    private static void Finish(bool success,string message) {
        SessionState.SetBool(Key,false);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/BbangValidationResult.txt",(success ? "PASS\n" : "FAIL\n")+message);
        Debug.Log("BBANG_VALIDATION_"+(success?"PASS: ":"FAIL: ")+message);
        _error=success?null:message;
        if(EditorApplication.isPlaying) { _exitWhenStopped=true; EditorApplication.ExitPlaymode(); }
        else EditorApplication.Exit(success?0:1);
    }
}
#endif
