# GAME DESIGN DOCUMENT (GDD)

**Proje Adı:** `26370901035-OyunGeliştirme` *(Geçici proje adı; `ProjectSettings.asset` üzerinden alınmıştır)*  
**Geliştirici / Sahip:** Muhammed Erkam Sakman  
**Motor ve Sürüm:** Unity `6000.3.17f1` (`URP 17.3.0`)  
**Doküman Tarihi:** 21 Aralık 2026  
**Doküman Durumu:** Mevcut Proje Analizine Dayalı Teknik & Tasarım Dokümantasyonu

---

## İçindekiler

1. [Game Overview](#1-game-overview)
2. [Core Gameplay](#2-core-gameplay)
3. [Player Character](#3-player-character)
4. [Combat System](#4-combat-system)
5. [Boss Design](#5-boss-design)
6. [Enemy Design](#6-enemy-design)
7. [Level and World Design](#7-level-and-world-design)
8. [UI/UX Design](#8-uiux-design)
9. [Animation and Audio](#9-animation-and-audio)
10. [Technical Design](#10-technical-design)
11. [Game Flow](#11-game-flow)
12. [Current Development Status](#12-current-development-status)
13. [Appendix](#13-appendix)

---

## 1. Game Overview

| Özellik | Değer / Durum |
| :--- | :--- |
| **Oyun Adı** | `26370901035-OyunGeliştirme` *(Geçici proje adı; oyun içi özel bir başlık logosu/metni henüz tanımlanmamıştır)* |
| **Tür (Genre)** | 3D Birinci Şahıs Aksiyon / Ortaçağ Fantezi Savaş Prototipi |
| **Kamera Perspektifi** | Birinci Şahıs (FPS) — `Character` objesi altındaki `Main Camera` pivotu |
| **Hedef Platform** | PC / Masaüstü (`PC_RPAsset` aktif, fare + klavye kontrolleri; `Mobile_RPAsset` projede bulunsa da mobil girdi sistemi yoktur) |
| **Oyuncu Kitlesi** | Belirtilmemiş *(Projede hedef kitle dokümantasyonu yer almamaktadır)* |

### Oyun Konsepti ve Temel Amaç
Oyuncu, ortaçağ çöl şehri (`Polylised - Medieval Desert City`) temalı bir dünyada birinci şahıs bakış açısından hareket eder; şehir içinde devriye gezen düşmanlarla (`Enemy`) savaşır, sandıkları (`ChestController`) açarak karakter güçlendirmeleri ve minimap özelliği kazanır, kapılardan (`GateCollider`) geçer ve boss geçitleri (`BossGate`) üzerinden boss arenalarına (`Boss1`, `Boss2`, `Boss3`) ulaşmayı amaçlar.

### Mevcut Öne Çıkan Mekanikler
* **Otomatik Savunma Duruşu:** Oyuncu hareket etmediği ve saldırmadığı anlarda otomatik olarak savunma moduna geçer; gelen düşman ve boss hasarını `%50` azaltır.
* **Sandık Tabanlı Güçlendirme Sistemi (`StatesController`):** Sahnedeki sandıklar açılarak `MiniMap`, `X2HP`, `X2SP`, `X2MP`, `X2Attack` ve `SpecialAttack` durumlarını aktif eder.
* **Skorla Ölçeklenen Zorluk (`EnemyController`):** Öldürülen her normal düşman skoru `+1` artırır; artan skor hem oyuncunun aldığı `enemyDamage` değerini hem de düşmanların canını artırır.
* **Çoklu Saldırı Modelli Boss Savaşı (`Boss1` - `GolemBoss`):** Yakın, orta ve alan menziline göre 3 farklı saldırı seçen, NavMesh bağımsız doğrudan takipli Golem boss karşılaşması.

### Genel Oyun Deneyimi
Mevcut yapı itibarıyla oyun, temel hareket-savaş-keşif döngüsü çalışan `GameplayScene` ve aktif bir Golem Boss savaşı içeren `Boss1` sahnesinden oluşan bir dikey kesit / prototip deneyimi sunmaktadır.

---

## 2. Core Gameplay

### Temel Oynanış Döngüsü
1. **Başlangıç:** Oyuncu `MainMenu` sahnesinden `Play` butonuna basarak `GameplayScene` sahnesine girer.
2. **Keşif ve Güçlenme:** Oyuncu şehir içinde gezer, sandıklara yaklaşıp `E` tuşuyla sandıkları açarak `X2HP`, `X2SP`, `X2MP` veya `SpecialAttack` durumlarını açar.
3. **Savaş:** Devriye gezen düşmanlar oyuncuyu görüş konisinde tespit edip kovalar; oyuncu sol tık ile saldırır veya sabit durarak savunma yapar.
4. **Geçitler ve Boss Geçişi:** `GateCollider` ile sahne içi kapılardan geçilir; `BossGate` tetikleyicileriyle `Boss1`, `Boss2` veya `Boss3` sahnelerine geçiş hedeflenir.
5. **Boss Karşılaşması (`Boss1`):** Oyuncu Golem'in algılama menziline (`60` birim) girdiğinde Golem oyuncuyu takip eder ve mesafeye uygun saldırılar yapar; oyuncu Golem'in canını sıfırlayarak onu alt etmeye çalışır.

### Başarısızlık ve Başarı Koşulları
* **Başarısızlık (Game Over):** Oyuncunun canı (`currentHp`) `0` veya altına düştüğünde ya da oyuncu `Water` katmanındaki bir tetikleyiciye temas ettiğinde `PlayerController.EndGame()` çalışır, `DeathPanel` açılır ve `2` saniye sonra `MainMenu` sahnesi yüklenir.
* **Başarı / Kazanma Koşulu:** `GolemBoss` öldürüldüğünde ölüm animasyonu oynar ve Golem devre dışı kalır; ancak projede **henüz bir zafer ekranı, ödül veya ana menüye/sonraki sahneye dönüş tetikleyen kazanma koşulu uygulanmamıştır**.

---

## 3. Player Character

Oyuncu karakteri `Character` GameObject'i üzerinde `Tag: Player`, `CharacterController` ve `PlayerController` bileşenleriyle yönetilir (`GameplayScene` ve `Boss1` sahnelerinde ölçek: `(2, 2, 2)`).

### Hareket ve Kontrol Sistemi (`PlayerController.cs`)
* **Yürüme:** `W, A, S, D` veya yön tuşları (`Input.GetAxisRaw("Horizontal" / "Vertical")`), hız: `moveSpeed = 5`.
* **Koşma:** Hareket halindeyken `LeftShift` tuşu basılıysa ve `currentSp > 0` ise `runSpeed = 10` hızında koşar; saniyede `runSpNeed = 1` SP tüketir.
* **Kamera Bakışı (`Look`):** Fare X ekseni gövdeyi (`transform.Rotate`), Fare Y ekseni `cameraPivot` (`Main Camera`) objesini `[-85°, +85°]` aralığında döndürür (`mouseSensitivity = 2`). İmleç `Start()` içinde kilitlenir ve gizlenir.
* **Yerçekimi:** `gravity = -10` (sahne ayarı; script varsayılanı `-20`). Saldırı sırasında (`Time.time < nextAttackTime`) yatay hareket `Vector3.zero` olarak kilitlenir.

### Kaynaklar (HP, SP, MP) ve Yenilenme
| Kaynak | Sahne Başlangıç (`GameplayScene` / `Boss1`) | Script Varsayılanı | Yenilenme Hızı (`regen`) | Gecikme (`regenDelay`) | `StatesController` Çarpanı |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **HP (Can)** | `50` | `100` | `1 / sn` | `2 sn` | `X2HP` → `2x` |
| **SP (Stamina)** | `50` | `100` | `1 / sn` | `2 sn` | `X2SP` → `2x` |
| **MP (Mana)** | `50` | `100` | `1 / sn` | `2 sn` | `X2MP` → `2x` |

* **Otomatik Gizlenme:** Herhangi bir kaynak `FullSliderHideDelay` (`5` saniye) boyunca tam dolu kalırsa ilgili HUD slider'ı gizlenir; kaynak azaldığında tekrar görünür olur.
* **Özel Güç (`TryUseSpecialPower`):** `specialPowerMpNeed = 20` MP tüketen `TryUseSpecialPower()` metodu `PlayerController` içinde tanımlıdır ancak **henüz hiçbir girdi veya yetenek tarafından çağrılmamaktadır**.

### Savunma ve Hasar Alma
* **Otomatik Savunma:** `!isWalking && !isRunning && !isAttacking` durumunda `isDefending = true` olur ve `defenceImage` aktifleşir.
* **Hasar Azaltma:** `EnemyAttack` trigger'ına çarpıldığında veya `GolemBoss` saldırısında `IsDefending` true ise gelen hasar `0.5x` (`%50` azaltılmış) olarak `TakeDamage` metoduna iletilir.
* **Hasar Efekti:** `TakeDamage` çağrıldığında `damageFlashRenderer` (`WK_HeavyIntantry` `SkinnedMeshRenderer`) materyalinin `_BaseColor` / `_Color` özelliği `0.1s` süreyle kırmızıya (`damageFlashColor`) döner. *(Not: Mevcut kodda `TakeDamage` içinde `PlayDamageFlash()` iki kez çağrılmaktadır.)*

---

## 4. Combat System

### Oyuncu Saldırı Sistemi ve Hitbox
* **Tetikleme:** Sol fare tuşu (`Input.GetMouseButtonDown(0)`) ile `PlayerController.Attack()` çağrılır.
* **Maliyet ve Zamanlama:** `attackSpNeed = 10` SP gerektirir (yetersizse `spSliderAnimator` üzerinde `"NotEnough"` trigger'ı çalışır). Saldırı başladığında `animator.SetTrigger("Attack")` tetiklenir; `attackColliderDelay` (`0.2s` sahnede) sonrasında `Character/AttackCollider` (`Tag: PlayerAttack`) aktif edilir ve `attackCooldown` (`1s`) bitene kadar aktif kalır.
* **Cooldown Göstergesi:** `attackCooldownImage.fillAmount` saldırı süresince `0`'dan `1`'e dolar.

### Hasar Algılama ve Mevcut Çift-Mekanizma Durumu
* **Düşmanlara Karşı (`Enemy`):** Hem `Enemy.OnTriggerEnter` (`other.CompareTag("PlayerAttack")`) hem de `PlayerController.OnTriggerStay` (`other.CompareTag("Enemy")`) hasar uygular. `PlayerController` içindeki `hitEnemies` `HashSet`'i hiç temizlenmediği (`Clear()` çağrısı yok) için `OnTriggerStay` aynı düşmana yalnızca bir kez hasar verebilir; sonraki vuruşlar `Enemy.OnTriggerEnter` üzerinden işler.
* **Golem Boss'a Karşı (`GolemBoss`):** `GolemBoss`, `OnTriggerEnter` ve `OnTriggerStay` içinde `"PlayerAttack"` tag'li collider'ı algılar; `playerAttackHitRegistered` kilidi sayesinde `AttackCollider` aktif kaldığı sürece tek bir saldırıdan **yalnızca bir kez** `playerController.AttackPower` (`25`, `X2Attack` ile `50`) hasar alır.
* **Düşmanlardan Gelen Hasar:** `Enemy.prefab` üzerindeki `AttackCollider` (`Tag: EnemyAttack`) sürekli aktif (`m_IsActive: 1`) durumdadır ve `PlayerController.OnTriggerEnter` ile `enemyDamage` (`1 + score`) hasar verir.

---

## 5. Boss Design

### 5.1. Boss 1: Golem (`Boss1.unity`)

#### Genel Tasarım ve Rol
`Boss1` sahnesinin ana boss düşmanıdır (`Golem` GameObject'i, ölçek `(5, 5, 5)`, başlangıç konumu `(-326.03, 1.53, -93.3)`). `GolemBoss.cs` bileşeniyle yönetilen yakın ve orta menzilli ağır bir dövüşçüdür.

#### Can, Hareket ve Algılama Sistemi
* **Can Sistemi:** `maxHealth = 500`, `currentHealth = 500`. Can yönetimi `GolemBoss.TakeDamage(float damage)` içinde merkezi olarak tutulur ve `OnHealthChanged(currentHealth, maxHealth)` event'i ile `GolemBossUI` bileşenine bildirilir.
* **NavMesh Bağımsız Hareket:** `Kinematic Rigidbody` (`rb.isKinematic = true`, `Interpolate`, `ContinuousSpeculative`) ve `FixedUpdate` içinde `rb.MovePosition` / `rb.MoveRotation` kullanır.
* **Algılama ve Takip:** `detectionRange = 60` birim içine giren `"Player"` hedeflenir; `movementUpdateInterval = 0.05s` ile konum örneklenir, `movementSpeed = 6` ve `rotationSpeed = 360°/sn` ile `stoppingDistance = 6` sınırına kadar ilerlenir.
* **Engel ve Zemin Kontrolü:** `Physics.SphereCastNonAlloc` (`obstacleDetectionRadius = 2.2`, `obstacleDetectionDistance = 4.5`) ile duvarlardan kayma/kaçış yönlendirmesi, `Physics.RaycastNonAlloc` (`groundCheckDistance = 3`, `gravity = -20`) ile zemin hizalaması yapılır.

#### Saldırı Türleri ve Parametreleri
| Saldırı Adı | Animator Trigger | Seçim Menzili | Etki Yarıçapı (`ImpactRadius`) | Hasar | Cooldown | Vuruş Zamanı (`NormalizedTime`) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Swiping** | `Swiping` | `0 – 6.5` | `7.5` | `15` | `2.5 sn` | `0.45` |
| **JumpAttack** | `JumpAttack` | `4 – 14` | `10` | `30` | `6.0 sn` | `0.55` |
| **Roar** | `Roar` | `0 – 12` | `12` | `20` | `8.0 sn` | `0.40` |

* **Akıllı Seçim (`SelectAttack`):** Yalnızca menzil ve cooldown şartlarını sağlayan saldırılar aday olur. Birden fazla aday varsa son kullanılan saldırı (`lastAttack`) elenir; çok yakın mesafede (`<= swipingRange * 0.75f`) `Swiping` önceliklendirilir.
* **Hasar Uygulama:** Her saldırıda en fazla bir kez (`hasDealtDamageThisAttack`), belirtilen `NormalizedTime` eşiğinde ve oyuncu etki yarıçapı içindeyse hasar verilir. `PlayerController.IsDefending` aktifse hasar `%50` azaltılır. Saldırı boyunca yatay hareket ve dönme kilitlenir.

#### Boss HUD ve Ölüm Sistemi
* **Boss HUD (`GolemBossUI.cs`):** `Boss1.unity` içindeki `Canvas` altında `GolemBossHUD` objesi ekranın üst ortasında **GOLEM** başlığı ve kırmızı `Slider` can barı gösterir; hasar alındığında `smoothSpeed = 8` ile yumuşak azalır.
* **Ölüm (`EnterDying` / `UpdateDying`):** Can `<= 0` olduğunda durum `BossState.Dying` olur, `bodyCollider.enabled = false` yapılır, saldırı trigger'ları temizlenir ve `"Dying"` trigger'ı bir kez çalıştırılır. Animasyon tamamlandığında (`normalizedTime >= 0.98f`) `OnDeathCompleted` tetiklenir, Golem devre dışı kalır ve `hideAfterDeath = true` olduğu için HUD gizlenir.

### 5.2. Boss 2 ve Boss 3 (`Boss2.unity`, `Boss3.unity`)
* **Mevcut Durum:** `Boss2.unity` (~8 KB) ve `Boss3.unity` (~8 KB) yalnızca varsayılan `Main Camera` ve `Directional Light` içeren **boş şablon sahnelerdir**. İçlerinde boss karakteri, çevre tasarımı, UI veya oyun mantığı henüz bulunmamaktadır.

---

## 6. Enemy Design

### Mevcut Düşman Türü: Undead Infantry (`Enemy.prefab`)
* **Kullanılan Sahne:** Yalnızca `GameplayScene.unity` içinde `EnemyController` tarafından `53` adet spawn/devriye noktası kullanılarak maksimum `50` adet olacak şekilde üretilir.
* **Bileşenler:** `NavMeshAgent`, `Animator` (`EnemyAnimator.controller`), `Enemy.cs` ve çocuk obje `AttackCollider` (`Tag: EnemyAttack`).
* **Davranış Akışı:**
  1. **Devriye (`UpdatePatrol`):** `EnemyController.AssignNextDestination` ile atanan noktalar arasında `NavMesh` üzerinden yürür; rastgele aralıklarla (`minPauseInterval = 10`, `maxPauseInterval = 20`) duraklar (`2–5 sn`).
  2. **Görüş (`FindVisiblePlayer`):** `0.2s` aralıkla `Physics.OverlapSphereNonAlloc` (`visionRange = 25`, `visionAngle = 110°`) ve `Physics.Raycast` ile `Player` arar.
  3. **Takip ve Saldırı (`UpdateChase`):** Oyuncuyu gördüğünde kovalar; `attackDistance = 1.5` içine girince durup oyuncuya döner ve `attackInterval = 1.5s` aralıkla `animator.SetTrigger("attack")` tetikler. *(Not: Kodda `EndChase()` metodu tanımlı olsa da hiçbir yerden çağrılmamaktadır.)*
* **Can ve Bilinen Teknik Kısıt:** `Enemy.prefab` üzerinde `maxHealth: 1` serileştirilmiştir. Ayrıca `Enemy.cs` içinde `baseMaxHealth` alanı `Awake()`'te atanmadığı için `0f` kalmaktadır; ilk düşman öldüğünde `ApplyScoreBonus(score)` tüm aktif düşmanların `maxHealth` değerini `0 + score` değerine çekmektedir.

---

## 7. Level and World Design

| Sahne | Dosya Yolu | Build Settings | Durum ve İçerik |
| :--- | :--- | :--- | :--- |
| **MainMenu** | [MainMenu.unity](file:///d:/Projects/26370901035/Assets/Scenes/MainMenu.unity) | Index `0` (Aktif) | Arka plan çöl şehri + şövalye modeli, `Play` ve `Exit` butonları |
| **GameplayScene** | [GameplayScene.unity](file:///d:/Projects/26370901035/Assets/Scenes/GameplayScene.unity) | Index `1` (Aktif) | Ortaçağ çöl şehri, `NavMesh-Plane`, `Character`, `EnemyController` (53 nokta), 4 sandık, 1 `GateCollider`, 3 `BossGate`, HUD ve Minimap |
| **Boss1** | [Boss1.unity](file:///d:/Projects/26370901035/Assets/Scenes/Boss1.unity) | **Ekli Değil** | Açık arena, `Character`, `Golem` (`GolemBoss`), `GolemBossHUD`, `GateCollider` ve 3 `BossGate` *(kapı UI/player referansları `null`)* |
| **Boss2** | [Boss2.unity](file:///d:/Projects/26370901035/Assets/Scenes/Boss2.unity) | **Ekli Değil** | Boş şablon sahne (yalnızca Camera + Directional Light) |
| **Boss3** | [Boss3.unity](file:///d:/Projects/26370901035/Assets/Scenes/Boss3.unity) | **Ekli Değil** | Boş şablon sahne (yalnızca Camera + Directional Light) |

### Etkileşimli Objeler ve Geçitler
* **Sandıklar (`ChestController`):** `GameplayScene` içinde `4` adet bulunur (`X2HP`, `X2SP`, `X2MP`, `SpecialAttack`). Oyuncu yaklaşınca `"Sandığı açmak için \"E\" basın."` mesajı gösterir ve `E` ile açılır. *(`miniMap` ve `X2Attack` için sahnede sandık atanmamıştır.)*
* **İç Kapılar (`GateCollider`):** `E` tuşuna basıldığında ekranı `TeleportPanel` ile karartıp (`fadeDuration = 1s`) oyuncuyu `teleportTarget.position` noktasına taşır.
* **Boss Kapıları (`BossGate`):** `E` tuşuna basıldığında ekranı karartıp `SceneManager.LoadScene(BossSceneName)` çağırır (`Boss1`, `Boss2`, `Boss3`). *(Not: `Boss1`, `Boss2`, `Boss3` Build Settings'e ekli olmadığı için çalışma zamanında yüklenemez; ayrıca `Boss1.unity` içindeki kapıların `interactionText`, `panel` ve `player` referansları `null` durumdadır.)*

---

## 8. UI/UX Design

* **Canvas ve Ölçekleme:** Hem `GameplayScene` hem `Boss1` sahnelerinde `Canvas` (`RenderMode: Screen Space - Overlay`) üzerinde `CanvasScaler` (`UiScaleMode: Scale With Screen Size`, `ReferenceResolution: 1920x1080`, `MatchWidthOrHeight: 0.5`) kullanılır.
* **TMP Font Kullanımı:** Tüm metinlerde `TextMeshProUGUI` ve varsayılan `LiberationSans SDF` font asset'i kullanılmaktadır.
* **Ana Menü (`MainMenu.unity`):** `PlayButton` (`GameplayScene` yükler) ve `ExitButton` (`Application.Quit()`).
* **Oyun İçi HUD (`GameplayScene` & `Boss1`):**
  * **Kaynak Barları:** `HpSlider`, `SpSlider` (`SliderAnimation.controller` ile `"NotEnough"` animasyonu), `MpSlider`.
  * **Durum İkonları (`StatesController`):** `MapImage`, `X2HeartImage`, `X2SPImage`, `X2MPImage`, `X2Text (TMP)` *(Not: `specialAttackObject` her iki sahnede de `null`)*; `AttackImage` (cooldown dolumu) ve `DefenceModeImage` (savunma göstergesi).
  * **Bilgi ve Skor:** `InfoText (TMP)` (etkileşim mesajları), `ScoreText (TMP)` (`"Score: X"`).
  * **Minimap (`MiniMap.cs`):** `states.miniMap` aktifse `M` tuşuyla `Closed` → `Compact` (`orthoSize = 25`) → `Expanded` (`orthoSize = 50`) arasında geçiş yapar.
  * **Ölüm ve Geçiş Panelleri:** `DeathPanel` (ölüm anında açılır) ve `TeleportPanel` (kapı geçişlerinde kararma/açılma).
* **Boss HUD (`Boss1.unity` - `GolemBossHUD`):** Ekranın üst orta kısmında yer alan **GOLEM** isim etiketi (`32pt` Bold) ve koyu arka planlı kırmızı `BossHealthSlider`.

---

## 9. Animation and Audio

### Animator Controller Yapıları ve Parametreler
| Controller | Kullanıldığı Obje | Parametreler | State'ler |
| :--- | :--- | :--- | :--- |
| **[CharacterAnimator.controller](file:///d:/Projects/26370901035/Assets/Animations/Character/CharacterAnimator.controller)** | `Character` (Oyuncu) | `Walk` (Bool), `Run` (Bool), `Attack` (Trigger) | `WK_heavy_infantry_05_combat_idle`, `..._06_combat_walk`, `..._04_charge`, `..._08_attack_B` |
| **[EnemyAnimator.controller](file:///d:/Projects/26370901035/Assets/Animations/Enemy/EnemyAnimator.controller)** | `Enemy.prefab` | `walk` (Bool), `attack` (Trigger) | `UD_infantry_05_combat_idle`, `..._06_combat_walk`, `..._07_attack_A` |
| **[GolemAnimator.controller](file:///d:/Projects/26370901035/Assets/Animations/GolemAnimations/GolemAnimator.controller)** | `Golem` (`Boss1`) | `Run` (Bool), `Swiping` (Trigger), `JumpAttack` (Trigger), `Roar` (Trigger), `Dying` (Trigger) | `Idle`, `Run`, `Swiping`, `Jump Attack`, `Roar`, `Dying` |
| **Chest Animators** (`Gold`, `Old`, `Stone`) | Sandıklar | `Open` (Trigger) | `*Idle`, `*Open` |
| **[SliderAnimation.controller](file:///d:/Projects/26370901035/Assets/Animations/Sliders/SliderAnimation.controller)** | `SpSlider` | `NotEnough` (Trigger) | `SliderIdle`, `SliderNotEnough` |

* **Golem Animator Geçiş Notu:** `GolemAnimator.controller` içinde `Dying` state'ine yalnızca `Idle` ve `Run` state'lerinden geçiş vardır; saldırı state'leri (`Swiping`, `Jump Attack`, `Roar`) `ExitTime = 1` ile `Idle`/`Run`'a döner. `GolemBoss` bu yapıya uyumlu olarak saldırı sırasında ölürse `Run = false` ve `Dying` trigger'ı ile saldırı biter bitmez `Dying` state'ine geçer ve animasyon bitene kadar bekler.

### Ses Sistemi
* Projede **hiçbir ses dosyası (`.wav`, `.mp3`, `.ogg`), `AudioMixer` veya aktif `AudioSource` bulunmamaktadır** (yalnızca `Main Camera` üzerinde `AudioListener` vardır). Ses sistemi henüz uygulanmamıştır.

---

## 10. Technical Design

* **Unity Sürümü ve Pipeline:** Unity `6000.3.17f1`, Universal Render Pipeline (`URP 17.3.0`), `PC_RPAsset` (`RenderGraph` devre dışı).
* **Kullanılan Paketler:** `com.unity.ai.navigation` (`2.0.17`), `com.unity.inputsystem` (`1.19.0` — `activeInputHandler: 2` Both, kodlarda Legacy `Input` kullanılır), `com.unity.ugui` (`2.0.0`), `com.unity.timeline`, `com.unity.visualscripting`, `com.ivanmurzak.unity.mcp` (`2.1.1`).
* **Klasör Yapısı:** Özel kodlar `Assets/Scripts/` (`9` ana script) ve `Assets/Scripts/Boss/` (`GolemBoss.cs`, `GolemBossUI.cs`) altında toplanmıştır.
* **Scriptler Arası İletişim:**
  * `GolemBoss` ↔ `GolemBossUI`: C# `event` (`OnHealthChanged`, `OnDeathCompleted`).
  * `ChestController` → `StatesController` → `PlayerController` / `MiniMap`: Doğrudan Inspector referansı ve `Update()` içinde polling.
  * `EnemyController` ↔ `Enemy`: `Initialize`, `RegisterEnemyDeath`, `AssignNextDestination` metot çağrıları.
  * Fiziksel Çarpışmalar: `CharacterController` (Oyuncu), `Kinematic Rigidbody + MovePosition + SphereCastNonAlloc` (`GolemBoss`), `NavMeshAgent` (`Enemy` — yalnızca `GameplayScene`).
* **Bilinen Teknik Sınırlamalar:**
  * Sahne geçişlerinde kalıcı veri (`DontDestroyOnLoad` veya Save/Load) yoktur; `GameplayScene` buff'ları ve skor `Boss1`'e aktarılmaz.
  * `Boss1`, `Boss2`, `Boss3` sahneleri `EditorBuildSettings.asset` listesinde yoktur.
  * `GateCollider` (`CharacterController` üzerinde doğrudan `transform.position` ataması) fizik senkronizasyonu açısından hassastır.

---

## 11. Game Flow

```text
[MainMenu.unity]
   ├── ExitButton ──► Application.Quit()
   └── PlayButton ──► [GameplayScene.unity]
                         ├── Keşif & Sandıklar (ChestController -> StatesController)
                         ├── Düşman Savaşı (EnemyController & Enemy)
                         ├── İç Kapılar (GateCollider -> Sahne içi ışınlanma)
                         ├── Ölüm (HP <= 0 veya Water) ──► DeathPanel (2 sn) ──► [MainMenu.unity]
                         └── BossGate (E tuşu) ──► (Build Settings'e eklenirse) [Boss1.unity]
                                                      ├── Golem Boss Savaşı (GolemBoss + GolemBossHUD)
                                                      ├── Oyuncu Ölümü ──► DeathPanel (2 sn) ──► [MainMenu.unity]
                                                      └── Golem Ölümü ──► Dying Animasyonu ──► Golem & HUD Kapanır
```

*(Not: `Boss2` ve `Boss3` geçişleri sahne içi `BossGate` bileşenlerinde tanımlı olsa da hedef sahneler boş şablondur ve Build Settings'te yer almamaktadır.)*

---

## 12. Current Development Status

| Kategori | Sistemler ve Durum |
| :--- | :--- |
| **Implemented (Tamamlanmış)** | • `MainMenu` sahnesi ve `SceneManagement`<br>• `PlayerController` hareket, kamera, saldırı, savunma, HP/SP/MP yenilenmesi, hasar parlaması ve Game Over<br>• `GameplayScene` çevre, sandık açma (`ChestController`), buff bayrakları (`StatesController`), `MiniMap`, `GateCollider`<br>• `Boss1` sahnesinde NavMesh bağımsız `GolemBoss` AI, 3'lü saldırı seçimi, çift yönlü hasar, `Dying` ölüm sistemi ve `GolemBossUI` (GOLEM can barı) |
| **Partially Implemented (Kısmen Uygulanmış)** | • `Enemy` / `EnemyController` (`baseMaxHealth = 0` ve `Enemy.prefab` `maxHealth = 1` hatası, sürekli aktif `EnemyAttack` collider'ı, `EndChase` çağrılmaması)<br>• `BossGate` sahne geçişleri (`Boss1-3` Build Settings'te yok; `Boss1.unity` kapı referansları `null`)<br>• `SpecialAttack` (`StatesController` bayrağı ve `TryUseSpecialPower` var, girdi/efekt bağlantısı yok) |
| **Not Implemented (Henüz Yok)** | • `Boss2` ve `Boss3` sahne içerikleri ve boss AI'ları<br>• Ses efektleri, müzik ve `AudioSource` / `AudioMixer` altyapısı<br>• Oyun kazanma (Victory) ekranı ve sahneler arası kayıt/kalıcılık (Save/Load)<br>• New `InputSystem` aksiyon bağlantıları (`InputSystem_Actions` kullanılmıyor) |
| **Needs Verification (Doğrulanması Gereken)** | • Unity Editor'de derleme ve tüm `Boss1` Play Mode senaryoları (Golem takip/engel kaçışı, vuruş zamanlaması, HUD dolum/gizlenme, `Dying` geçişi)<br>• `GameplayScene` → `Boss1` canlı geçişi (Build Settings eklendikten sonra) |

---

## 13. Appendix

### Önemli Scriptler
* [PlayerController.cs](file:///d:/Projects/26370901035/Assets/Scripts/PlayerController.cs) — Oyuncu kontrolü, kaynaklar, saldırı/savunma ve ölüm.
* [GolemBoss.cs](file:///d:/Projects/26370901035/Assets/Scripts/Boss/GolemBoss.cs) — `Boss1` Golem yapay zekası, NavMesh'siz hareket, 3 saldırı ve ölüm.
* [GolemBossUI.cs](file:///d:/Projects/26370901035/Assets/Scripts/Boss/GolemBossUI.cs) — `Boss1` Golem isim ve can barı HUD kontrolcüsü.
* [Enemy.cs](file:///d:/Projects/26370901035/Assets/Scripts/Enemy.cs) & [EnemyController.cs](file:///d:/Projects/26370901035/Assets/Scripts/EnemyController.cs) — `GameplayScene` düşman spawn ve NavMesh AI.
* [StatesController.cs](file:///d:/Projects/26370901035/Assets/Scripts/StatesController.cs) & [ChestController.cs](file:///d:/Projects/26370901035/Assets/Scripts/ChestController.cs) — Güçlendirme durumları ve sandık etkileşimi.
* [MiniMap.cs](file:///d:/Projects/26370901035/Assets/Scripts/MiniMap.cs), [GateCollider.cs](file:///d:/Projects/26370901035/Assets/Scripts/GateCollider.cs), [BossGate.cs](file:///d:/Projects/26370901035/Assets/Scripts/BossGate.cs), [SceneManagement.cs](file:///d:/Projects/26370901035/Assets/Scripts/SceneManagement.cs).

### Teknik Terimler
* **URP (Universal Render Pipeline):** Unity'nin hafif ve ölçeklenebilir modern render altyapısı (`17.3.0`).
* **Kinematic `Rigidbody.MovePosition`:** Fizik motoru çarpışmalarını ve interpolasyonu koruyarak script üzerinden deterministik hareket sağlayan yöntem.
* **`NormalizedTime`:** Bir animasyon klibinin `0.0` (başlangıç) ile `1.0` (bitiş) arasındaki ilerleme oranı.
* **Hysteresis (`StoppingHysteresis`):** Hedef sınırında ileri-geri titremeyi önlemek için durma ve tekrar başlama mesafeleri arasına konulan tampon fark.
