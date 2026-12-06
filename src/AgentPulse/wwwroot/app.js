(() => {
  const I18N = {
    en: {
      tab_main: "Main Agents",
      tab_sub: "Subagents",
      tab_cot: "Live CoT Stream",
      tab_cache: "Cache & Cost",
      tab_local: "Local AI & GPU/RAM",
      tab_modules: "Skills · Plugins · MCP",
      tab_keys: "API Balances · Hooks",
      recent_ws_title: "Recent Projects · Workspaces (Newest)",
      trend_title: "7-Day Telemetry",
      trend_tab_eff: "Efficiency % · Saved",
      trend_tab_vol: "Tokens · Cost$",
      trend_tab_agent: "By Agent",
      main_roster_title: "Main Agents · Grouped by Model Family",
      sub_roster_title: "Subagents · Delegated Execution & Context",
      cot_stream_title: "Live Chain-of-Thought Stream (4-State Visibility)",
      cot_honesty_note: "Closed frontier APIs expose only summaries or hidden reasoning counts; local models stream raw token-by-token CoT when the SSE tap proxy is enabled.",
      cache_daily_title: "Daily Tokens · Cache Hit Rate · Net Savings (After Write Surcharge)",
      cache_bust_title: "Cache-Bust & 5m TTL Cliff Alert Log",
      gpu_title: "PC System RAM & GPU VRAM Telemetry",
      tap_proxy_title: "Opt-In Local AI SSE Tap Proxy (Raw CoT + KV Cache)",
      tap_proxy_note: "OFF by default. Streams token-level Raw CoT and KV cache hit metrics on 127.0.0.1:17421 for local models. Cloud OAuth endpoints are never proxied.",
      local_models_title: "Loaded & Installed Local Models (Gemma/Qwen/Custom) & RAM Spill",
      proc_mem_title: "Detected Editors · Apps · Terminals · Local AI Memory (RAM + VRAM)",
      modules_title: "Skills · Plugins · Subagents · MCP Servers (Left Status LEDs)",
      api_balance_title: "API Balances · Admin Spend · Manual Budgets (DPAPI Encrypted)",
      api_balance_note: "API keys are encrypted with Windows DPAPI (CurrentUser scope) and never stored in plaintext on disk.",
      hooks_title: "Real-Time HTTP Hooks · StatusLine & OpenTelemetry Snippets",
      lan_title: "Subscription Tiers & Settings",
      compact_btn: "◧ Compact",
      expand_btn: "◩ Full Window",
      pin_btn: "Pin",
      billing_sub_short: "Subscription",
      billing_api_short: "API PAYG",
      mask_on: "🔒 Mask ON",
      mask_off: "🔓 Mask OFF",
      quota_5h: "5h Limit",
      quota_7d: "Weekly",
      quota_no_limit: "[No Limit]",
      quota_disconnected: "Not connected yet",
      quota_waiting: "Quota not received",
      quota_remaining: "Left",
      quota_used: "Used",
      quota_reset: "Reset",
      connected_badge: "Connected",
      disconnected_badge: "Offline",
      kpi_today_tokens: "Today's Tokens (In + Out)",
      kpi_cache_hit: "Fleet Cache Hit & Net Savings",
      kpi_active_agents: "Active Agents & Loop Alerts",
      kpi_local_mem: "System RAM & GPU VRAM",
      net_saved: "Net Saved",
      cost_eq: "API Eq.",
      cost_actual: "PAYG Spend",
      loop_ok: "Loops OK",
      loop_warn: "Loop Alerts",
      cache_bust_tag: "Cache Bust",
      ctx_cond: "Cond",
      ctx_harn: "Harness",
      ctx_prompt: "Prompt",
      ctx_mod: "Module",
      cmp_active_mains: "Active Main Agents (5h / Weekly)",
      cmp_subagents: "Subagents",
      cmp_skills: "Active Skills",
      cmp_plugins: "Active Plugins",
      cmp_recent_folders: "Recent Workspaces (Newest)",
      cmp_no_active: "No active main agents",
      cmp_no_folders: "No recent workspace paths",
      cache_hit_label: "Cache Hit Rate",
      all_agents: "All Agents",
      pause_cot: "⏸ Pause",
      resume_cot: "▶ Resume",
      search_modules: "Filter name or ecosystem...",
      active_now: "Active Now (Green LED)",
      inactive_standby: "Installed · Idle (Gray LED)",
      save_btn: "Save",
      delete_btn: "Delete",
      save_settings: "Save Settings",
      sub_plans_heading: "Subscription Tier Override (Auto if detectable)",
      plan_apply: "Apply Tiers",
      total_short: "total",
      legend_cache: "Cache Read (Sky Blue)",
      legend_other: "Other Tokens (Green)",
      expand_short: "◩ Full",
      payg_balance: "Balance",
      payg_reported_spend: "Reported Spend",
      payg_local_est: "Local Est.",
      payg_unconfigured: "Key not configured",
      tf_7d_total: "7d Total Tokens",
      tf_7d_hit: "7d Cache Hit",
      tf_7d_saved: "7d Net Saved",
      local_7d_tok: "7d Local",
      local_meter_lbl: "Local Usage",
      turns_unit: "turns",
      hook_connect_btn: "⚡ 1-Click Connect Official %",
      hook_connected_lbl: "StatusLine Hook Linked",
      gemini_drawer_btn: "Gemini Separate Quota",
      gemini_drawer_note: "Consumer Gemini Web/App uses a separate cloud pool without local logs. Gemini CLI (~/.gemini/tmp) is tracked automatically when installed.",
      help_title: "AgentPulse Visual Guide & Activation Conditions",
      help_tab_tour: "Annotated Screen Guide",
      help_tab_activation: "How Quotas & Telemetry Activate",
      help_close: "Close",
      guide_1_title: "① Brand & Live Agent Discovery",
      guide_1_desc: "Auto-detects Claude Code, Codex, Antigravity, Grok, Ollama, and LM Studio locally (Green = detected, Gray = not found).",
      guide_2_title: "② Billing Switch, ? Guide & Compact Mode",
      guide_2_desc: "Slide green Subscription ⇄ API PAYG switch, open this ? guide in 8 languages, or shrink into the always-on-top mini window.",
      guide_3_title: "③ 4 Parallel Frontier Cards + Gemini Drawer",
      guide_3_desc: "Claude Code, Codex, Antigravity (collapsible Gemini CLI drawer), and Grok. All 4 cards use pure solid white bars; LIVE = official %, ~EST = local cost estimate + predicted reset.",
      guide_4_title: "④ Fleet KPIs & Stacked RAM / VRAM",
      guide_4_desc: "Shows today's tokens, fleet Cache Hit % (Sky Blue) + net savings, active/loop counts, and stacked PC RAM + GPU VRAM gauges (Green).",
      guide_5_title: "⑤ Recent Workspaces & 3-View 7-Day Chart",
      guide_5_desc: "Newest touched project paths on the left; switch 7-day Efficiency %·Saved / Volume·Cost$ / By-Agent share on the right.",
      guide_6_title: "⑥ Deep Inspection Tabs",
      guide_6_desc: "Switch between Main Agents, Subagents, Live CoT Stream, Daily Cache/Cost Table, Local AI Memory, Skill/Plugin LEDs, and DPAPI Keys.",
      act_claude_desc: "Logs (~/.claude/projects) activate automatically. Click '⚡ 1-Click Connect Official %' once to safely chain statusLine in ~/.claude/settings.json and persist 5h/7d %.",
      act_codex_desc: "Run Codex once in terminal/app: local rollout logs (~/.codex/sessions) automatically emit official rate_limits & plan_type (Pro 100 hides 5h with [No Limit]).",
      act_agy_desc: "Antigravity transcripts (~/.gemini/antigravity/brain) track real 5h/7d tokens. Gemini CLI (~/.gemini/tmp) appears inside the collapsible ▾ Gemini drawer.",
      act_grok_desc: "Install xAI Grok CLI (~/.grok or GROK_HOME) or configure an xAI Management Key in API Balances to illuminate and track Grok telemetry.",
      act_local_desc: "Run Ollama (:11434), LM Studio (:1234), llama.cpp (:8080), or vLLM (:8000). Enable SSE Tap Proxy (:17421) for raw CoT & KV cache hits.",
      quota_not_reported: "Not reported",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "Estimated 5h / 7d Caps ($ USD API-eq, optional)",
      apply_caps_btn: "Save Caps"
    },
    es: {
      tab_main: "Agentes Principales",
      tab_sub: "Subagentes",
      tab_cot: "Flujo CoT en Vivo",
      tab_cache: "Caché y Costos",
      tab_local: "IA Local y GPU/RAM",
      tab_modules: "Skills · Plugins · MCP",
      tab_keys: "Saldos API · Hooks",
      recent_ws_title: "Proyectos Recientes · Espacios de Trabajo",
      trend_title: "Telemetría 7 Días",
      trend_tab_eff: "Eficiencia % · Ahorro",
      trend_tab_vol: "Tokens · Costo$",
      trend_tab_agent: "Por Agente",
      main_roster_title: "Agentes Principales · Por Familia de Modelos",
      sub_roster_title: "Subagentes · Ejecución Delegada y Contexto",
      cot_stream_title: "Flujo de Pensamiento (CoT) en Vivo · 4 Estados",
      cot_honesty_note: "Las API comerciales solo muestran resúmenes o conteos cifrados; los modelos locales transmiten CoT sin procesar mediante el proxy SSE opcional.",
      cache_daily_title: "Tokens Diarios · Tasa de Caché · Ahorro Neto",
      cache_bust_title: "Alertas de Cache-Bust y Expiración TTL (5m)",
      gpu_title: "Telemetría de RAM del Sistema y VRAM de GPU",
      tap_proxy_title: "Proxy SSE Local Opcional (Raw CoT + KV Cache)",
      tap_proxy_note: "Desactivado por defecto. Registra CoT sin procesar y caché KV en 127.0.0.1:17421 para modelos locales. Nunca intercepta OAuth en la nube.",
      local_models_title: "Modelos Locales (Gemma/Qwen/Personalizados) y Desbordamiento RAM",
      proc_mem_title: "Editores · Apps · Terminales · IA Local (RAM + VRAM)",
      modules_title: "Skills · Plugins · Subagentes · Servidores MCP (LED Izquierdo)",
      api_balance_title: "Saldos API · Gasto Admin · Presupuestos (Cifrado DPAPI)",
      api_balance_note: "Las claves API se cifran con Windows DPAPI (usuario actual) y nunca se guardan en texto plano.",
      hooks_title: "Hooks HTTP en Tiempo Real · StatusLine y OpenTelemetry",
      lan_title: "Planes de Suscripción y Ajustes",
      compact_btn: "◧ Compacto",
      expand_btn: "◩ Ventana Completa",
      pin_btn: "Fijar",
      billing_sub_short: "Suscripción",
      billing_api_short: "API Pago/Uso",
      mask_on: "🔒 Máscara ON",
      mask_off: "🔓 Máscara OFF",
      quota_5h: "Límite 5h",
      quota_7d: "Semanal",
      quota_no_limit: "[Sin Límite]",
      quota_disconnected: "Sin conexión",
      quota_waiting: "Cuota no recibida",
      quota_remaining: "Restante",
      quota_used: "Usado",
      quota_reset: "Reinicio",
      connected_badge: "Conectado",
      disconnected_badge: "Sin conexión",
      kpi_today_tokens: "Tokens de Hoy (Entrada + Salida)",
      kpi_cache_hit: "Aciertos de Caché y Ahorro Neto",
      kpi_active_agents: "Agentes Activos y Alertas de Bucle",
      kpi_local_mem: "RAM del Sistema y VRAM GPU",
      net_saved: "Ahorro Neto",
      cost_eq: "Equiv. API",
      cost_actual: "Gasto PAYG",
      loop_ok: "Bucles OK",
      loop_warn: "Alerta de Bucle",
      cache_bust_tag: "Fallo de Caché",
      ctx_cond: "Cond",
      ctx_harn: "Entorno",
      ctx_prompt: "Prompt",
      ctx_mod: "Módulo",
      cmp_active_mains: "Agentes Activos (5h / Semanal)",
      cmp_subagents: "Subagentes",
      cmp_skills: "Skills Activos",
      cmp_plugins: "Plugins Activos",
      cmp_recent_folders: "Proyectos Recientes",
      cmp_no_active: "Sin agentes principales activos",
      cmp_no_folders: "Sin rutas recientes",
      cache_hit_label: "Tasa de Caché",
      all_agents: "Todos los Agentes",
      pause_cot: "⏸ Pausar",
      resume_cot: "▶ Reanudar",
      search_modules: "Filtrar nombre o ecosistema...",
      active_now: "Activo Ahora (LED Verde)",
      inactive_standby: "Instalado · Inactivo (LED Gris)",
      save_btn: "Guardar",
      delete_btn: "Eliminar",
      save_settings: "Guardar Ajustes",
      sub_plans_heading: "Planes de Suscripción (Auto si detectable)",
      plan_apply: "Aplicar Planes",
      total_short: "total",
      legend_cache: "Lectura Caché (Celeste)",
      legend_other: "Otros Tokens (Verde)",
      expand_short: "◩ Completo",
      payg_balance: "Saldo",
      payg_reported_spend: "Gasto Reportado",
      payg_local_est: "Est. Local",
      payg_unconfigured: "Clave no configurada",
      tf_7d_total: "Tokens 7 días",
      tf_7d_hit: "Caché 7 días",
      tf_7d_saved: "Ahorro 7 días",
      local_7d_tok: "Local 7d",
      local_meter_lbl: "Uso Local",
      turns_unit: "turnos",
      hook_connect_btn: "⚡ Conectar % Oficial",
      hook_connected_lbl: "StatusLine Conectado",
      gemini_drawer_btn: "Cuota Separada de Gemini",
      gemini_drawer_note: "Gemini Web/App usa nube independiente sin logs locales. Gemini CLI (~/.gemini/tmp) se detecta automáticamente al instalarse.",
      help_title: "AgentPulse Guía Visual y Activación",
      help_tab_tour: "Guía Anotada de Pantalla",
      help_tab_activation: "Condiciones de Activación",
      help_close: "Cerrar",
      guide_1_title: "① Marca y Detección Local",
      guide_1_desc: "Detecta Claude Code, Codex, Antigravity, Grok, Ollama y LM Studio automáticamente (Verde = detectado).",
      guide_2_title: "② Interruptor Verde, Ayuda ? y Compacto",
      guide_2_desc: "Cambia entre Suscripción ⇄ API PAYG, abre esta guía ? en 8 idiomas o pasa al modo flotante.",
      guide_3_title: "③ 4 Tarjetas Frontera + Panel Gemini",
      guide_3_desc: "Claude Code, Codex, Antigravity (cajón desplegable de Gemini) y Grok. Todas las barras son blanco puro sólido; LIVE = % oficial, ~EST = estimación local + reinicio previsto.",
      guide_4_title: "④ KPIs y RAM / VRAM Apiladas",
      guide_4_desc: "Tokens de hoy, tasa de caché (celeste), agentes activos y barras verdes de RAM + VRAM.",
      guide_5_title: "⑤ Proyectos Recientes y Gráfico 7 Días",
      guide_5_desc: "Cambia entre Eficiencia %·Ahorro, Volumen·Costo$ y Desglose por Agente.",
      guide_6_title: "⑥ Pestañas de Inspección Profunda",
      guide_6_desc: "Agentes principales, subagentes, CoT en vivo, tabla diaria, memoria local, LEDs y claves DPAPI.",
      act_claude_desc: "Los logs (~/.claude/projects) se activan solos. Pulsa '⚡ Conectar % Oficial' una vez para vincular statusLine sin dañar tu config.",
      act_codex_desc: "Al usar Codex, ~/.codex/sessions reporta rate_limits y plan_type oficiales automáticamente.",
      act_agy_desc: "Antigravity lee logs locales en ~/.gemini/antigravity/brain; Gemini CLI aparece dentro del cajón ▾ Gemini.",
      act_grok_desc: "Instala Grok CLI (~/.grok) o añade una clave xAI en Saldos API para activar la tarjeta Grok.",
      act_local_desc: "Inicia Ollama (:11434), LM Studio (:1234), llama.cpp o vLLM. Activa SSE Tap Proxy (:17421) para CoT sin procesar.",
      quota_not_reported: "No reportado",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "Límites Estimados 5h / 7d ($ USD API-eq)",
      apply_caps_btn: "Guardar Límites"
    },
    ja: {
      tab_main: "メインエージェント",
      tab_sub: "サブエージェント",
      tab_cot: "リアルタイム思考 (CoT)",
      tab_cache: "キャッシュ & コスト",
      tab_local: "ローカルAI & GPU/RAM",
      tab_modules: "スキル · プラグイン · MCP",
      tab_keys: "API残高 · Hooks設定",
      recent_ws_title: "最近のプロジェクト · 作業パス (新しい順)",
      trend_title: "7日間テレメトリ",
      trend_tab_eff: "効率 % · 節約$",
      trend_tab_vol: "トークン · 費用$",
      trend_tab_agent: "エージェント別",
      main_roster_title: "メインエージェント · モデルファミリー別監視",
      sub_roster_title: "サブエージェント · 委任階層と実行コンテキスト",
      cot_stream_title: "リアルタイム思考 (CoT) ストリーム · 4状態可視化",
      cot_honesty_note: "商用APIは要約または暗号化トークン数のみ提供し、ローカルモデルはSSEプロキシ有効時に生のCoTを逐次中継します。",
      cache_daily_title: "日別トークン · キャッシュ命中率 · 純節約額",
      cache_bust_title: "キャッシュバースト & 5分TTL期限切れ警告履歴",
      gpu_title: "PCシステムRAM & GPU VRAM状態",
      tap_proxy_title: "ローカルAI SSEタッププロキシ (Raw CoT + KVキャッシュ)",
      tap_proxy_note: "既定OFF。有効化すると127.0.0.1:17421でローカルモデルのRaw CoTとKVキャッシュ命中率を計測します。クラウドOAuthは中継しません。",
      local_models_title: "ロード済み・ローカルモデル (Gemma/Qwen/カスタム) & RAMスピル",
      proc_mem_title: "検出されたエディタ · アプリ · 端末 · ローカルAIメモリ (RAM + VRAM)",
      modules_title: "スキル · プラグイン · サブエージェント · MCP (左LED表示)",
      api_balance_title: "API残高 · Admin利用額 · プリペイド予算台帳 (DPAPI暗号化)",
      api_balance_note: "APIキーはWindows DPAPIで暗号化保存され、ディスクに平文で保存されません。",
      hooks_title: "リアルタイムHTTP Hooks · StatusLine & OpenTelemetry設定",
      lan_title: "サブスクリプションプランと設定",
      compact_btn: "◧ コンパクト",
      expand_btn: "◩ 全画面",
      pin_btn: "最前面",
      billing_sub_short: "サブスク",
      billing_api_short: "API従量課金",
      mask_on: "🔒 マスク ON",
      mask_off: "🔓 マスク OFF",
      quota_5h: "5時間枠",
      quota_7d: "週間枠",
      quota_no_limit: "[制限なし]",
      quota_disconnected: "未接続",
      quota_waiting: "クォータ未受信",
      quota_remaining: "残り",
      quota_used: "使用",
      quota_reset: "リセット",
      connected_badge: "接続済み",
      disconnected_badge: "未接続",
      kpi_today_tokens: "本日のトークン (入力 + 出力)",
      kpi_cache_hit: "キャッシュ命中率 & 純節約額",
      kpi_active_agents: "稼働中エージェント & 警告",
      kpi_local_mem: "システムRAM & GPU VRAM",
      net_saved: "純節約",
      cost_eq: "API換算",
      cost_actual: "実API支出",
      loop_ok: "ループ正常",
      loop_warn: "ループ警告",
      cache_bust_tag: "キャッシュ切れ",
      ctx_cond: "条件",
      ctx_harn: "ハーネス",
      ctx_prompt: "プロンプト",
      ctx_mod: "モジュール",
      cmp_active_mains: "稼働中メインエージェント (5h / 週間)",
      cmp_subagents: "サブエージェント",
      cmp_skills: "有効スキル",
      cmp_plugins: "有効プラグイン",
      cmp_recent_folders: "最近の操作プロジェクト",
      cmp_no_active: "稼働中のメインエージェントなし",
      cmp_no_folders: "最近の作業パスなし",
      cache_hit_label: "キャッシュ命中率",
      all_agents: "すべてのエージェント",
      pause_cot: "⏸ 一時停止",
      resume_cot: "▶ 再開",
      search_modules: "名前・エコシステム検索...",
      active_now: "稼働中 (緑LED)",
      inactive_standby: "インストール済み · 待機中 (灰LED)",
      save_btn: "保存",
      delete_btn: "削除",
      save_settings: "設定保存",
      sub_plans_heading: "プラン設定 (自動検出または手動指定)",
      plan_apply: "プラン適用",
      total_short: "全",
      legend_cache: "キャッシュ読込 (水色)",
      legend_other: "その他トークン (緑)",
      expand_short: "◩ 全画面",
      payg_balance: "残高",
      payg_reported_spend: "公式請求額",
      payg_local_est: "ローカル推定",
      payg_unconfigured: "キー未設定",
      tf_7d_total: "7日総トークン",
      tf_7d_hit: "7日命中率",
      tf_7d_saved: "7日純節約",
      local_7d_tok: "7日ローカル",
      local_meter_lbl: "ローカル実測",
      turns_unit: "ターン",
      hook_connect_btn: "⚡ 公式%を1クリック接続",
      hook_connected_lbl: "StatusLine連携中",
      gemini_drawer_btn: "Gemini 別枠使用量",
      gemini_drawer_note: "Gemini Web/Appはクラウド別枠のためローカルログがありません。Gemini CLI (~/.gemini/tmp) 導入時に自動表示されます。",
      help_title: "AgentPulse 使い方ガイド & 発動条件",
      help_tab_tour: "画面図解ガイド",
      help_tab_activation: "各エージェントの発動条件",
      help_close: "閉じる",
      guide_1_title: "① ロゴ & 接続インジケーター",
      guide_1_desc: "Claude Code, Codex, Antigravity, Grok, Ollama, LM Studioをローカル自動検知（緑＝接続中）。",
      guide_2_title: "② 緑スイッチ・? ヘルプ・コンパクト化",
      guide_2_desc: "サブスク⇄API従量課金を左右緑スイッチで切替。? で図解表示、◧ でミニ監視窓へ。",
      guide_3_title: "③ 4大フロンティア枠 + Gemini展開",
      guide_3_desc: "Claude Code, Codex, Antigravity(配下に▾ Gemini), Grok。全4枠とも純白バーに統一(LIVE＝公式%・~EST＝予測残量＋予測リセット)。",
      guide_4_title: "④ 本日のKPI & RAM / VRAM 2段ゲージ",
      guide_4_desc: "総トークン・水色キャッシュ命中率・稼働状態・緑色のシステムRAMとGPU VRAM表示。",
      guide_5_title: "⑤ 最近のパス & 3モード7日グラフ",
      guide_5_desc: "右上で「効率%・節約$」「トークン・費用$」「エージェント別」の3視点に切替可能。",
      guide_6_title: "⑥ 詳細分析タブ",
      guide_6_desc: "メイン・サブ分離、リアルタイムCoT、日別コスト表、ローカルLLMメモリ、スキルLED、DPAPIキー管理。",
      act_claude_desc: "ログ(~/.claude/projects)を自動取得。⚡ボタンで ~/.claude/settings.json に安全にstatusLineを連結し5h/7d公式%を受信します。",
      act_codex_desc: "Codex実行時に ~/.codex/sessions から公式 rate_limits と plan_type (Pro 100等) を自動取得します。",
      act_agy_desc: "Antigravityのローカルログで5h/7dトークンを集計。Gemini CLI枠はカード内 ▾ Gemini で開閉できます。",
      act_grok_desc: "xAI Grok CLI (~/.grok または GROK_HOME) 導入、またはAPIキー設定で有効化されます。",
      act_local_desc: "Ollama (:11434), LM Studio (:1234), llama.cpp 等を起動。SSEプロキシ(:17421)有効で生CoT表示。",
      quota_not_reported: "未報告",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "5h / 7d 推定上限 ($ USD API換算・任意)",
      apply_caps_btn: "上限を保存"
    },
    ko: {
      tab_main: "메인 에이전트",
      tab_sub: "서브 에이전트",
      tab_cot: "실시간 사고 스트림 (CoT)",
      tab_cache: "캐시 & 비용 분석",
      tab_local: "로컬 AI & GPU/RAM",
      tab_modules: "스킬 · 플러그인 · MCP",
      tab_keys: "API 잔액 · Hooks 설정",
      recent_ws_title: "최근 작업 프로젝트 · 경로 (최신순)",
      trend_title: "7일 텔레메트리 분석",
      trend_tab_eff: "효율 % · 절감$",
      trend_tab_vol: "토큰 · 비용$",
      trend_tab_agent: "에이전트별",
      main_roster_title: "메인 에이전트 · 모델 패밀리별 실시간 관제",
      sub_roster_title: "서브 에이전트 · 파견 계층 및 실행 컨텍스트",
      cot_stream_title: "실시간 사고(CoT) 스트림 · 4상태 투명 관제",
      cot_honesty_note: "상용 프런티어 API는 요약문(Summary) 또는 암호화 토큰 수만 제공하며, 로컬 모델은 SSE 탭 프록시 활성화 시 토큰 단위 Raw CoT를 중계합니다.",
      cache_daily_title: "일간 토큰 · 캐시 적중률 · 순 절감액(쓰기 할증 차감)",
      cache_bust_title: "캐시 버스트(Cache-Bust) & 5분 TTL 절벽 경보 이력",
      gpu_title: "PC 시스템 RAM & GPU VRAM 상태",
      tap_proxy_title: "선택형 로컬 AI SSE 탭 프록시 (Raw CoT + KV 캐시)",
      tap_proxy_note: "기본값 OFF. 활성화하면 127.0.0.1:17421에서 로컬 모델의 Raw CoT와 KV 캐시 적중률을 중계합니다. 클라우드 OAuth 도메인은 프록시하지 않습니다.",
      local_models_title: "로드된 · 설치된 로컬 모델(Gemma/Qwen/커스텀) & RAM 스필",
      proc_mem_title: "감지된 에디터 · 앱 · 터미널 · 로컬 AI 메모리 (RAM + PDH VRAM)",
      modules_title: "스킬 · 플러그인 · 서브에이전트 · MCP 서버 (좌측 상태 LED)",
      api_balance_title: "API 키 잔액 · Admin 비용 · 선불 예산 원장 (Windows DPAPI 암호화 저장)",
      api_balance_note: "입력한 API 키는 Windows DPAPI(현재 사용자 전용)로 암호화되어 저장되며 디스크에 평문으로 남지 않습니다.",
      hooks_title: "실시간 HTTP Hooks · StatusLine & OpenTelemetry 스니펫",
      lan_title: "구독 플랜 · 추정 한도 및 설정",
      compact_btn: "◧ 간략화",
      expand_btn: "◩ 전체 창",
      pin_btn: "고정",
      billing_sub_short: "구독",
      billing_api_short: "API 종량제",
      mask_on: "🔒 마스킹 ON",
      mask_off: "🔓 마스킹 OFF",
      quota_5h: "5시간 한도",
      quota_7d: "주간 한도",
      quota_no_limit: "[제한 없음]",
      quota_disconnected: "아직 연결안됨",
      quota_waiting: "쿼터 미수신",
      quota_remaining: "잔여",
      quota_used: "사용",
      quota_reset: "리셋",
      connected_badge: "연결됨",
      disconnected_badge: "미연결",
      kpi_today_tokens: "오늘 사용 토큰 (입력 + 출력)",
      kpi_cache_hit: "플릿 캐싱 적중률 & 순 절감액",
      kpi_active_agents: "실시간 활성 에이전트 & 경보",
      kpi_local_mem: "시스템 RAM & GPU VRAM",
      net_saved: "순 절감",
      cost_eq: "API 환산액",
      cost_actual: "실제 API 지출",
      loop_ok: "루프 정상",
      loop_warn: "루프 경보",
      cache_bust_tag: "캐시 버스트",
      ctx_cond: "조건",
      ctx_harn: "하네스",
      ctx_prompt: "프롬프트",
      ctx_mod: "모듈",
      cmp_active_mains: "활성 메인 에이전트 (5h / 주간)",
      cmp_subagents: "서브 에이전트",
      cmp_skills: "활성 스킬",
      cmp_plugins: "활성 플러그인",
      cmp_recent_folders: "최근 조작 프로젝트 · 경로",
      cmp_no_active: "현재 활동 중인 메인 에이전트 없음",
      cmp_no_folders: "최근 작업 경로 없음",
      cache_hit_label: "캐시 적중률",
      all_agents: "전체 에이전트",
      pause_cot: "⏸ 일시정지",
      resume_cot: "▶ 재개",
      search_modules: "이름·생태계 검색...",
      active_now: "실시간 발동 중 (초록불)",
      inactive_standby: "설치됨 · 현재 미사용 (회색불)",
      save_btn: "저장",
      delete_btn: "삭제",
      save_settings: "설정 저장",
      sub_plans_heading: "구독 등급 지정 (자동 감지 실패 시 비움)",
      plan_apply: "플랜 적용",
      total_short: "전체",
      legend_cache: "캐시 읽기 (하늘색)",
      legend_other: "기타 토큰 (초록색)",
      expand_short: "◩ 전체",
      payg_balance: "잔액",
      payg_reported_spend: "API 청구 지출",
      payg_local_est: "로컬 환산 추정",
      payg_unconfigured: "API 키 미등록",
      tf_7d_total: "7일 총 토큰",
      tf_7d_hit: "7일 캐시 적중률",
      tf_7d_saved: "7일 순 절감액",
      local_7d_tok: "최근 7일 로컬",
      local_meter_lbl: "로컬 실측",
      turns_unit: "턴",
      hook_connect_btn: "⚡ 공식 % 1클릭 연결",
      hook_connected_lbl: "StatusLine 훅 연결됨",
      gemini_drawer_btn: "Gemini 분리 한도 보기",
      gemini_drawer_note: "웹/앱 Gemini는 클라우드 전용이라 로컬 로그가 없습니다. 터미널용 Gemini CLI (~/.gemini/tmp) 설치·실행 시 아래에 자동 표시됩니다.",
      help_title: "AgentPulse 화면 가이드 & 발동 조건",
      help_tab_tour: "화면 캡처 도해 가이드",
      help_tab_activation: "사용량 출현(발동) 조건",
      help_close: "닫기",
      guide_1_title: "① 브랜드 로고 & 로컬 에이전트 감지",
      guide_1_desc: "PC 내 Claude Code·Codex·Antigravity·Grok·Ollama·LM Studio 설치/실행 여부를 자동 탐지해 불을 켭니다.",
      guide_2_title: "② 초록 모드 스위치 · ? 가이드 · ◧ 간략화",
      guide_2_desc: "구독⇄API 종량제를 양쪽 초록 스위치로 전환하고, ? 로 사용법을 열며, ◧ 간략화로 미니 플로팅 창을 켭니다.",
      guide_3_title: "③ 4대 프런티어 카드 (흰색 규격 통일)",
      guide_3_desc: "Claude Code, Codex, Antigravity(▾ Gemini 서랍), Grok. 4개 모두 순백색 바 규격 통일(LIVE=공식%, ~EST=추정 잔여량+예측 리셋).",
      guide_4_title: "④ 일간 KPI & RAM/VRAM 2단 게이지",
      guide_4_desc: "오늘 토큰, 하늘색 캐시 적중률·순 절감액, 활성 에이전트/루프 경보, 위아래 초록색 RAM·VRAM 게이지입니다.",
      guide_5_title: "⑤ 최근 작업 경로 & 3모드 7일 그래프",
      guide_5_desc: "우측 탭으로 [효율%·절감$] / [토큰·비용$] / [에이전트별 비중] 3가지 실전 뷰를 즉시 전환합니다.",
      guide_6_title: "⑥ 상세 관제 탭 (메인·서브·CoT·스킬·API)",
      guide_6_desc: "메인/서브 분리, 실시간 사고(CoT), 일간 비용표, 로컬 AI 메모리, 스킬/플러그인 좌측 LED, DPAPI 키 설정을 제공합니다.",
      act_claude_desc: "~/.claude/projects 로그로 즉시 집계됩니다. 카드 내 '⚡ 공식 % 1클릭 연결'을 누르면 ~/.claude/settings.json에 statusLine을 안전 병합해 5h/7d %를 수신·유지합니다.",
      act_codex_desc: "Codex를 1회 이상 실행하면 ~/.codex/sessions 로그의 rate_limits와 plan_type(Pro 100 등)을 읽어 자동 표기·영속화합니다.",
      act_agy_desc: "~/.gemini/antigravity/brain 로컬 로그로 5h/7d 추정 잔여량·예측 리셋을 표시하며, 별도 Gemini CLI 한도는 ▾ Gemini 서랍에 접어둡니다.",
      act_grok_desc: "xAI Grok CLI (~/.grok 또는 GROK_HOME) 설치·실행 또는 API 잔액 탭에 xAI 키 등록 시 Grok 카드가 연결됩니다.",
      act_local_desc: "Ollama(:11434), LM Studio(:1234), llama.cpp(:8080), vLLM(:8000) 실행 시 자동 감지되며 프록시(:17421)로 Raw CoT까지 중계합니다.",
      quota_not_reported: "미보고",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "5h / 7d 추정 한도 기준 ($ USD API 환산, 선택)",
      apply_caps_btn: "기준 저장"
    },
    mn: {
      tab_main: "Үндсэн Агентууд",
      tab_sub: "Дэд Агентууд",
      tab_cot: "Шууд Бодлын Урсгал (CoT)",
      tab_cache: "Кэш ба Зардал",
      tab_local: "Локал AI ба GPU/RAM",
      tab_modules: "Ур чадвар · Нэмэлт · MCP",
      tab_keys: "API Үлдэгдэл · Hooks",
      recent_ws_title: "Сүүлийн Төслүүд · Ажлын Зам (Шинээс)",
      trend_title: "7 Хоногийн Телеметр",
      trend_tab_eff: "Үр ашиг % · Хэмнэлт",
      trend_tab_vol: "Токен · Зардал$",
      trend_tab_agent: "Агентаар",
      main_roster_title: "Үндсэн Агентууд · Загварын Бүлгээр",
      sub_roster_title: "Дэд Агентууд · Шилжүүлсэн Ажил ба Контекст",
      cot_stream_title: "Шууд Бодлын Урсгал (CoT) · 4 Төлөв",
      cot_honesty_note: "Арилжааны API нь зөвхөн хураангуй эсвэл шифрлэсэн тоог харуулдаг; локал загвар нь SSE прокси асаалттай үед шууд CoT дамжуулна.",
      cache_daily_title: "Өдрийн Токен · Кэш Онолт · Цэвэр Хэмнэлт",
      cache_bust_title: "Cache-Bust ба 5м TTL Хугацаа Дууссан Анхааруулга",
      gpu_title: "Системийн RAM ба GPU VRAM Төлөв",
      tap_proxy_title: "Сонголтын Локал AI SSE Прокси (Raw CoT + KV Кэш)",
      tap_proxy_note: "Анхдагчаар унтарсан. 127.0.0.1:17421 дээр локал загварын Raw CoT ба KV кэшийг хэмжинэ. Үүлэн OAuth дамжуулахгүй.",
      local_models_title: "Ачаалагдсан Локал Загварууд (Gemma/Qwen/Бусад) ба RAM Халилт",
      proc_mem_title: "Илэрсэн Редактор · Апп · Терминал · Локал AI Санах ой",
      modules_title: "Ур чадвар · Нэмэлт · Дэд Агент · MCP (Зүүн LED)",
      api_balance_title: "API Үлдэгдэл · Админ Зардал · Төсөв (DPAPI Шифрлэлт)",
      api_balance_note: "Оруулсан API түлхүүр Windows DPAPI-аар шифрлэгдэж хадгалагдана.",
      hooks_title: "Шууд HTTP Hooks · StatusLine ба OpenTelemetry",
      lan_title: "Захиалгын Төрөл ба Тохиргоо",
      compact_btn: "◧ Жижигрүүлэх",
      expand_btn: "◩ Бүтэн Цонх",
      pin_btn: "Тогтоох",
      billing_sub_short: "Захиалга",
      billing_api_short: "API Төлбөртэй",
      mask_on: "🔒 Нууцлал ON",
      mask_off: "🔓 Нууцлал OFF",
      quota_5h: "5 цагийн хязгаар",
      quota_7d: "7 хоногийн хязгаар",
      quota_no_limit: "[Хязгааргүй]",
      quota_disconnected: "Холбогдоогүй",
      quota_waiting: "Квот ирээгүй",
      quota_remaining: "Үлдсэн",
      quota_used: "Ашигласан",
      quota_reset: "Шинэчлэлт",
      connected_badge: "Холбогдсон",
      disconnected_badge: "Салсан",
      kpi_today_tokens: "Өнөөдрийн Токен (Оролт + Гаралт)",
      kpi_cache_hit: "Нийт Кэш Онолт ба Хэмнэлт",
      kpi_active_agents: "Идэвхтэй Агент ба Анхааруулга",
      kpi_local_mem: "Системийн RAM ба GPU VRAM",
      net_saved: "Цэвэр Хэмнэлт",
      cost_eq: "API Дүйцэх",
      cost_actual: "Бодит Зардал",
      loop_ok: "Давталт Хэвийн",
      loop_warn: "Давталтын Сэрэмжлүүлэг",
      cache_bust_tag: "Кэш Тасралт",
      ctx_cond: "Нөхцөл",
      ctx_harn: "Орчин",
      ctx_prompt: "Промпт",
      ctx_mod: "Модуль",
      cmp_active_mains: "Идэвхтэй Үндсэн Агент (5ц / 7х)",
      cmp_subagents: "Дэд Агент",
      cmp_skills: "Идэвхтэй Ур чадвар",
      cmp_plugins: "Идэвхтэй Нэмэлт",
      cmp_recent_folders: "Сүүлд Ажилласан Төслүүд",
      cmp_no_active: "Идэвхтэй үндсэн агент алга",
      cmp_no_folders: "Сүүлийн зам алга",
      cache_hit_label: "Кэш Онолтын Хувь",
      all_agents: "Бүх Агентууд",
      pause_cot: "⏸ Түр зогсоох",
      resume_cot: "▶ Үргэлжлүүлэх",
      search_modules: "Нэр эсвэл төрлөөр шүүх...",
      active_now: "Ажиллаж байна (Ногоон LED)",
      inactive_standby: "Суулгасан · Хүлээж байна (Саарал LED)",
      save_btn: "Хадгалах",
      delete_btn: "Устгах",
      save_settings: "Тохиргоо Хадгалах",
      sub_plans_heading: "Багцын Түвшин (Илэрвэл автоматаар)",
      plan_apply: "Хэрэглэх",
      total_short: "нийт",
      legend_cache: "Кэш Уншилт (Цэнхэр)",
      legend_other: "Бусад Токен (Ногоон)",
      expand_short: "◩ Бүтэн",
      payg_balance: "Үлдэгдэл",
      payg_reported_spend: "Тайлагнасан Зардал",
      payg_local_est: "Локал Тооцоо",
      payg_unconfigured: "Түлхүүр оруулаагүй",
      tf_7d_total: "7х Нийт Токен",
      tf_7d_hit: "7х Кэш Хувь",
      tf_7d_saved: "7х Хэмнэлт",
      local_7d_tok: "7х Локал",
      local_meter_lbl: "Локал Хэмжээ",
      turns_unit: "алхам",
      hook_connect_btn: "⚡ Албан % 1-дарж холбох",
      hook_connected_lbl: "StatusLine холбогдсон",
      gemini_drawer_btn: "Gemini Тусдаа Квот",
      gemini_drawer_note: "Вэб Gemini нь локал логгүй. Gemini CLI (~/.gemini/tmp) суулгасан үед энд автоматаар харагдана.",
      help_title: "AgentPulse Дэлгэцийн Гарын Авлага",
      help_tab_tour: "Тайлбартай Дэлгэц",
      help_tab_activation: "Идэвхжих Нөхцөлүүд",
      help_close: "Хаах",
      guide_1_title: "① Лого ба Локал Илрүүлэлт",
      guide_1_desc: "Claude Code, Codex, Antigravity, Grok, Ollama, LM Studio-г автоматаар илрүүлнэ.",
      guide_2_title: "② Ногоон Шилжүүлэгч · ? Заавар · Жижиг Цонх",
      guide_2_desc: "Захиалга ⇄ API төлбөртэй горимыг ногоон товчоор сольж, ? гарын авлага эсвэл мини цонх нээнэ.",
      guide_3_title: "③ 4 Агент Карт + Gemini Шургуулга",
      guide_3_desc: "Claude Code, Codex, Antigravity (дотор нь ▾ Gemini), Grok. Бүгд цэвэр цагаан: LIVE = албан %, ~EST = тооцоолсон үлдэгдэл + шинэчлэлт.",
      guide_4_title: "④ KPI ба RAM / VRAM Хос Шугам",
      guide_4_desc: "Өнөөдрийн токен, цэнхэр кэш онолт, идэвхтэй агент ба RAM/VRAM ногоон хэмжүүр.",
      guide_5_title: "⑤ Сүүлийн Төслүүд ба 3-Төрөлт График",
      guide_5_desc: "Үр ашиг % · Хэмжээ ба Зардал · Агент бүрийн хувийг сольж харна.",
      guide_6_title: "⑥ Нарийвчилсан Табууд",
      guide_6_desc: "Үндсэн/Дэд агент, шууд CoT, өдрийн хүснэгт, GPU/RAM, ур чадварын LED болон DPAPI түлхүүрүүд.",
      act_claude_desc: "~/.claude/projects лог автоматаар уншигдана. ⚡ товчоор statusLine холбосноор 5ц/7х % хадгалагдана.",
      act_codex_desc: "Codex-г ажиллуулмагц ~/.codex/sessions дахь албан ёсны rate_limits ба plan_type гарч ирнэ.",
      act_agy_desc: "~/.gemini/antigravity/brain логоос локал токеныг шууд харуулна; Gemini CLI доор нь эвхэгдэнэ.",
      act_grok_desc: "Grok CLI (~/.grok) суулгах эсвэл xAI түлхүүр нэмэхэд Grok карт идэвхжинэ.",
      act_local_desc: "Ollama (:11434), LM Studio (:1234), llama.cpp асаахад илэрнэ.",
      quota_not_reported: "Мэдэгдээгүй",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "5h / 7d Тооцооны Хязгаар ($ USD API-eq)",
      apply_caps_btn: "Хадгалах"
    },
    ru: {
      tab_main: "Основные Агенты",
      tab_sub: "Субагенты",
      tab_cot: "Поток Мыслей (CoT)",
      tab_cache: "Кэш и Затраты",
      tab_local: "Локальный ИИ и GPU/RAM",
      tab_modules: "Навыки · Плагины · MCP",
      tab_keys: "Баланс API · Hooks",
      recent_ws_title: "Недавние Проекты · Рабочие Пути",
      trend_title: "Телеметрия 7 Дней",
      trend_tab_eff: "Эффект. % · Экон.",
      trend_tab_vol: "Токены · Цена$",
      trend_tab_agent: "По Агентам",
      main_roster_title: "Основные Агенты · По Семействам Моделей",
      sub_roster_title: "Субагенты · Контекст и Делегирование",
      cot_stream_title: "Поток Размышлений (CoT) · 4 Состояния",
      cot_honesty_note: "Коммерческие API отдают только сводки или скрытые счётчики; локальные модели передают сырой CoT через локальный SSE-прокси.",
      cache_daily_title: "Токены по Дням · Попадание в Кэш · Чистая Экономия",
      cache_bust_title: "Сбросы Кэша (Cache-Bust) и Оповещения TTL 5м",
      gpu_title: "Системная ОЗУ (RAM) и Видеопамять (VRAM)",
      tap_proxy_title: "Локальный SSE-Прокси для ИИ (Raw CoT + KV Кэш)",
      tap_proxy_note: "По умолчанию ВЫКЛ. Измеряет Raw CoT и KV-кэш локальных моделей на 127.0.0.1:17421. Облачный OAuth не проксируется.",
      local_models_title: "Локальные Модели (Gemma/Qwen/Пользовательские) и Выгрузка в RAM",
      proc_mem_title: "Редакторы · Приложения · Терминалы · Локальный ИИ (RAM + VRAM)",
      modules_title: "Навыки · Плагины · Субагенты · MCP-серверы (LED слева)",
      api_balance_title: "Баланс API · Расходы · Бюджеты (Шифрование DPAPI)",
      api_balance_note: "API-ключи шифруются через Windows DPAPI (текущий пользователь) и никогда не хранятся в открытом виде.",
      hooks_title: "HTTP Hooks · StatusLine и OpenTelemetry",
      lan_title: "Тарифы Подписки и Настройки",
      compact_btn: "◧ Компакт",
      expand_btn: "◩ Полное Окно",
      pin_btn: "Поверх",
      billing_sub_short: "Подписка",
      billing_api_short: "API PAYG",
      mask_on: "🔒 Маска ON",
      mask_off: "🔓 Маска OFF",
      quota_5h: "Лимит 5ч",
      quota_7d: "Неделя",
      quota_no_limit: "[Без лимита]",
      quota_disconnected: "Не подключено",
      quota_waiting: "Квота не получена",
      quota_remaining: "Осталось",
      quota_used: "Исп.",
      quota_reset: "Сброс",
      connected_badge: "Подключено",
      disconnected_badge: "Офлайн",
      kpi_today_tokens: "Токены Сегодня (Вход + Выход)",
      kpi_cache_hit: "Кэш-Попадания и Чистая Экономия",
      kpi_active_agents: "Активные Агенты и Оповещения",
      kpi_local_mem: "Системная RAM и GPU VRAM",
      net_saved: "Экономия",
      cost_eq: "Экв. API",
      cost_actual: "Расход PAYG",
      loop_ok: "Циклы ОК",
      loop_warn: "Предупр. Цикла",
      cache_bust_tag: "Сброс Кэша",
      ctx_cond: "Услов.",
      ctx_harn: "Среда",
      ctx_prompt: "Промпт",
      ctx_mod: "Модуль",
      cmp_active_mains: "Активные Агенты (5ч / Неделя)",
      cmp_subagents: "Субагенты",
      cmp_skills: "Активные Навыки",
      cmp_plugins: "Активные Плагины",
      cmp_recent_folders: "Недавние Проекты",
      cmp_no_active: "Нет активных основных агентов",
      cmp_no_folders: "Нет недавних путей",
      cache_hit_label: "Попадание в Кэш",
      all_agents: "Все Агенты",
      pause_cot: "⏸ Пауза",
      resume_cot: "▶ Продолжить",
      search_modules: "Поиск по имени или типу...",
      active_now: "Активно Сейчас (Зелёный LED)",
      inactive_standby: "Установлено · Ожидание (Серый LED)",
      save_btn: "Сохранить",
      delete_btn: "Удалить",
      save_settings: "Сохранить Настройки",
      sub_plans_heading: "Тарифы Подписки (Авто если доступен)",
      plan_apply: "Применить",
      total_short: "всего",
      legend_cache: "Чтение Кэша (Голубой)",
      legend_other: "Прочие Токены (Зелёный)",
      expand_short: "◩ Полн.",
      payg_balance: "Баланс",
      payg_reported_spend: "Офиц. расход",
      payg_local_est: "Лок. оценка",
      payg_unconfigured: "Ключ не задан",
      tf_7d_total: "Токены за 7д",
      tf_7d_hit: "Кэш за 7д",
      tf_7d_saved: "Экономия 7д",
      local_7d_tok: "Лок. 7д",
      local_meter_lbl: "Локально",
      turns_unit: "ходов",
      hook_connect_btn: "⚡ Подключить % в 1 клик",
      hook_connected_lbl: "StatusLine подключён",
      gemini_drawer_btn: "Квота Gemini (отдельно)",
      gemini_drawer_note: "Веб-Gemini работает в облаке без локальных логов. Gemini CLI (~/.gemini/tmp) отслеживается здесь при установке.",
      help_title: "AgentPulse Справочник и Активация",
      help_tab_tour: "Визуальный Тур по Экрану",
      help_tab_activation: "Условия Активации Квот",
      help_close: "Закрыть",
      guide_1_title: "① Логотип и Обнаружение Агентов",
      guide_1_desc: "Автоматически находит Claude Code, Codex, Antigravity, Grok, Ollama и LM Studio (Зелёный = активен).",
      guide_2_title: "② Зелёный Переключатель, ? Справка и Мини-окно",
      guide_2_desc: "Переключайте Подписка ⇄ API PAYG зелёным тумблером, откройте ? справку или ◧ компактный режим.",
      guide_3_title: "③ 4 Карты Лидеров + Панель Gemini",
      guide_3_desc: "Claude Code, Codex, Antigravity (внутри ▾ Gemini) и Grok. Все полосы чисто белые: LIVE = офиц. %, ~EST = оценка + прогноз сброса.",
      guide_4_title: "④ KPI и Двухуровневая Память RAM / VRAM",
      guide_4_desc: "Токены за день, кэш-попадания (голубой), циклы агентов и зелёные шкалы RAM + VRAM.",
      guide_5_title: "⑤ Недавние Пути и 3-Режимный График 7д",
      guide_5_desc: "Переключайте Эффект.%·Эконом. / Токены·Цена$ / Доли по Агентам.",
      guide_6_title: "⑥ Вкладки Детального Мониторинга",
      guide_6_desc: "Основные, субагенты, CoT-поток, таблица кэша, локальные модели, LED навыков и DPAPI-ключи.",
      act_claude_desc: "Логи (~/.claude/projects) читаются сразу. Нажмите ⚡ на карточке для безопасного подключения statusLine и сохранения квот.",
      act_codex_desc: "После запуска Codex (~/.codex/sessions) автоматически передаёт rate_limits и plan_type.",
      act_agy_desc: "Antigravity учитывает локальные токены 5ч/7д; Gemini CLI отображается внутри ▾ Gemini.",
      act_grok_desc: "Установите Grok CLI (~/.grok) или добавьте ключ xAI для активации карточки Grok.",
      act_local_desc: "Запустите Ollama (:11434), LM Studio (:1234) или llama.cpp; включите SSE-прокси (:17421) для Raw CoT.",
      quota_not_reported: "Не сообщается",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "Оценочные лимиты 5ч / 7д ($ USD API-экв.)",
      apply_caps_btn: "Сохранить"
    },
    "zh-CN": {
      tab_main: "主代理",
      tab_sub: "子代理",
      tab_cot: "实时思维链 (CoT)",
      tab_cache: "缓存与成本",
      tab_local: "本地 AI 与 GPU/RAM",
      tab_modules: "技能 · 插件 · MCP",
      tab_keys: "API余额 · Hooks设置",
      recent_ws_title: "最近项目 · 工作路径 (最新优先)",
      trend_title: "7天遥测分析",
      trend_tab_eff: "命中率% · 节省$",
      trend_tab_vol: "Token · 成本$",
      trend_tab_agent: "按代理统计",
      main_roster_title: "主代理 · 按模型家族实时监控",
      sub_roster_title: "子代理 · 委派层级与执行上下文",
      cot_stream_title: "实时思维链 (CoT) 流 · 4态透明监控",
      cot_honesty_note: "商业闭源 API 仅提供摘要或加密推理 Token 数；本地模型在开启 SSE 代理后可实时输出逐 Token 原生 CoT。",
      cache_daily_title: "每日 Token · 缓存命中率 · 净节省额",
      cache_bust_title: "缓存失效 (Cache-Bust) 与 5分钟 TTL 警报",
      gpu_title: "PC 系统内存 RAM 与 GPU 显存 VRAM 状态",
      tap_proxy_title: "可选本地 AI SSE 代理 (Raw CoT + KV缓存)",
      tap_proxy_note: "默认关闭。开启后在 127.0.0.1:17421 统计本地模型原生 CoT 与 KV 缓存命中率，绝不代理云端 OAuth 域名。",
      local_models_title: "已加载 / 已安装本地模型 (Gemma/Qwen/自定义) & 内存溢出",
      proc_mem_title: "已检测编辑器 · 应用 · 终端 · 本地 AI 进程内存",
      modules_title: "技能 · 插件 · 子代理 · MCP 服务器 (左侧状态灯)",
      api_balance_title: "API 余额 · Admin 账单 · 预付预算 (DPAPI 加密存储)",
      api_balance_note: "输入的 API Key 使用 Windows DPAPI (当前用户作用域) 加密保存，绝不以明文落盘。",
      hooks_title: "实时 HTTP Hooks · StatusLine 与 OpenTelemetry 示例",
      lan_title: "订阅套餐等级与环境设置",
      compact_btn: "◧ 精简",
      expand_btn: "◩ 完整窗口",
      pin_btn: "置顶",
      billing_sub_short: "订阅模式",
      billing_api_short: "API按量",
      mask_on: "🔒 隐私脱敏 ON",
      mask_off: "🔓 隐私脱敏 OFF",
      quota_5h: "5小时限额",
      quota_7d: "每周限额",
      quota_no_limit: "[无限制]",
      quota_disconnected: "尚未连接",
      quota_waiting: "未收到额度",
      quota_remaining: "剩余",
      quota_used: "已用",
      quota_reset: "重置",
      connected_badge: "已连接",
      disconnected_badge: "未连接",
      kpi_today_tokens: "今日 Token 总量 (输入 + 输出)",
      kpi_cache_hit: "全局缓存命中率与净节省",
      kpi_active_agents: "活跃代理与死循环警报",
      kpi_local_mem: "系统 RAM 与 GPU VRAM",
      net_saved: "净节省",
      cost_eq: "API折算",
      cost_actual: "实际API花费",
      loop_ok: "循环正常",
      loop_warn: "循环警报",
      cache_bust_tag: "缓存失效",
      ctx_cond: "条件",
      ctx_harn: "框架",
      ctx_prompt: "提示词",
      ctx_mod: "模块",
      cmp_active_mains: "活跃主代理 (5h / 每周)",
      cmp_subagents: "子代理",
      cmp_skills: "活跃技能",
      cmp_plugins: "活跃插件",
      cmp_recent_folders: "最近操作项目路径",
      cmp_no_active: "暂无活跃主代理",
      cmp_no_folders: "暂无最近工作区路径",
      cache_hit_label: "缓存命中率",
      all_agents: "全部代理",
      pause_cot: "⏸ 暂停",
      resume_cot: "▶ 继续",
      search_modules: "搜索名称或生态...",
      active_now: "实时触发中 (绿灯)",
      inactive_standby: "已安装 · 空闲 (灰灯)",
      save_btn: "保存",
      delete_btn: "删除",
      save_settings: "保存设置",
      sub_plans_heading: "订阅等级覆盖 (可检测时自动显示)",
      plan_apply: "应用套餐",
      total_short: "共",
      legend_cache: "缓存读取 (天蓝)",
      legend_other: "其他 Token (绿色)",
      expand_short: "◩ 完整",
      payg_balance: "余额",
      payg_reported_spend: "官方账单",
      payg_local_est: "本地估算",
      payg_unconfigured: "未配置 Key",
      tf_7d_total: "7天总 Token",
      tf_7d_hit: "7天命中率",
      tf_7d_saved: "7天净节省",
      local_7d_tok: "7天本地",
      local_meter_lbl: "本地实测",
      turns_unit: "轮",
      hook_connect_btn: "⚡ 一键连接官方%",
      hook_connected_lbl: "StatusLine 已联动",
      gemini_drawer_btn: "Gemini 独立额度",
      gemini_drawer_note: "网页端 Gemini 无本地日志；安装运行 Gemini CLI (~/.gemini/tmp) 后会在此折叠面板中自动显示。",
      help_title: "AgentPulse 界面图解与激活条件",
      help_tab_tour: "界面标注导览",
      help_tab_activation: "各代理激活与统计条件",
      help_close: "关闭",
      guide_1_title: "① 品牌图标与本地环境探测",
      guide_1_desc: "自动识别本机 Claude Code、Codex、Antigravity、Grok、Ollama 与 LM Studio（绿灯=已检测）。",
      guide_2_title: "② 绿色切换开关 · ? 指南 · ◧ 精简模式",
      guide_2_desc: "左右绿色滑块切换 订阅⇄API按量，点击 ? 查看多语言图文指南，或一键切换悬浮精简窗。",
      guide_3_title: "③ 四大前沿并行卡 + Gemini 折叠面板",
      guide_3_desc: "Claude Code、Codex、Antigravity（内含 ▾ Gemini）、Grok。统一纯白条：LIVE = 官方%，~EST = 本地推算残余 + 预测重置。",
      guide_4_title: "④ 核心 KPI 与 RAM / VRAM 双层进度条",
      guide_4_desc: "展示今日 Token、天蓝色缓存命中率与净节省、死循环警报以及上下并列的绿色 RAM/VRAM 条。",
      guide_5_title: "⑤ 最近路径与 3 视图 7 天图表",
      guide_5_desc: "右上可切换 命中率%·节省 / Token·成本 / 各代理占比 三种实战视角。",
      guide_6_title: "⑥ 深度监控分页",
      guide_6_desc: "主/子代理分栏、实时思维链 CoT、每日成本表、本地模型显存溢出、技能状态灯及 DPAPI 密钥库。",
      act_claude_desc: "自动读取 ~/.claude/projects 日志；点击卡片内 ⚡ 按钮可安全挂载 statusLine 以持久化 5h/7d 官方额度。",
      act_codex_desc: "运行一次 Codex 后，~/.codex/sessions 会自动输出官方 rate_limits 与 plan_type。",
      act_agy_desc: "从 ~/.gemini/antigravity/brain 统计本地 5h/7d Token，Gemini CLI 额度收纳于下方 ▾ Gemini 面板。",
      act_grok_desc: "安装 xAI Grok CLI (~/.grok) 或配置 xAI Key 即可点亮 Grok 卡片。",
      act_local_desc: "运行 Ollama (:11434)、LM Studio (:1234) 等即自动发现；开启 SSE 代理 (:17421) 可直出原生 CoT。",
      quota_not_reported: "未上报",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "5h / 7d 预估基准上限 ($ USD API等值，可选)",
      apply_caps_btn: "保存基准"
    },
    "zh-TW": {
      tab_main: "主代理",
      tab_sub: "子代理",
      tab_cot: "即時思維鏈 (CoT)",
      tab_cache: "快取與成本",
      tab_local: "本機 AI 與 GPU/RAM",
      tab_modules: "技能 · 外掛 · MCP",
      tab_keys: "API餘額 · Hooks設定",
      recent_ws_title: "近期專案 · 工作路徑 (最新優先)",
      trend_title: "7天遙測分析",
      trend_tab_eff: "命中率% · 節省$",
      trend_tab_vol: "Token · 成本$",
      trend_tab_agent: "依代理統計",
      main_roster_title: "主代理 · 依模型家族即時監控",
      sub_roster_title: "子代理 · 委派層級與執行上下文",
      cot_stream_title: "即時思維鏈 (CoT) 串流 · 4態透明監控",
      cot_honesty_note: "商業閉源 API 僅提供摘要或加密推理 Token 數；本機模型於啟用 SSE 代理後可即時輸出逐 Token 原生 CoT。",
      cache_daily_title: "每日 Token · 快取命中率 · 淨節省額",
      cache_bust_title: "快取失效 (Cache-Bust) 與 5分鐘 TTL 警報",
      gpu_title: "PC 系統記憶體 RAM 與 GPU 顯存 VRAM 狀態",
      tap_proxy_title: "可選本機 AI SSE 代理 (Raw CoT + KV快取)",
      tap_proxy_note: "預設關閉。啟用後於 127.0.0.1:17421 統計本機模型原生 CoT 與 KV 快取命中率，絕不代理雲端 OAuth 網域。",
      local_models_title: "已載入 / 已安裝本機模型 (Gemma/Qwen/自訂) & 記憶體溢位",
      proc_mem_title: "已偵測編輯器 · 應用程式 · 終端 · 本機 AI 記憶體",
      modules_title: "技能 · 外掛 · 子代理 · MCP 伺服器 (左側狀態燈)",
      api_balance_title: "API 餘額 · Admin 帳單 · 預付預算 (DPAPI 加密儲存)",
      api_balance_note: "輸入的 API Key 使用 Windows DPAPI (目前使用者範圍) 加密儲存，絕不以明文落盤。",
      hooks_title: "即時 HTTP Hooks · StatusLine 與 OpenTelemetry 範例",
      lan_title: "訂閱方案等級與環境設定",
      compact_btn: "◧ 精簡",
      expand_btn: "◩ 完整視窗",
      pin_btn: "置頂",
      billing_sub_short: "訂閱模式",
      billing_api_short: "API按量",
      mask_on: "🔒 隱私遮罩 ON",
      mask_off: "🔓 隱私遮罩 OFF",
      quota_5h: "5小時限額",
      quota_7d: "每週限額",
      quota_no_limit: "[無限制]",
      quota_disconnected: "尚未連線",
      quota_waiting: "尚未取得額度",
      quota_remaining: "剩餘",
      quota_used: "已用",
      quota_reset: "重設",
      connected_badge: "已連線",
      disconnected_badge: "未連線",
      kpi_today_tokens: "今日 Token 總量 (輸入 + 輸出)",
      kpi_cache_hit: "全域快取命中率與淨節省",
      kpi_active_agents: "活躍代理與迴圈警報",
      kpi_local_mem: "系統 RAM 與 GPU VRAM",
      net_saved: "淨節省",
      cost_eq: "API換算",
      cost_actual: "實際API花費",
      loop_ok: "迴圈正常",
      loop_warn: "迴圈警報",
      cache_bust_tag: "快取失效",
      ctx_cond: "條件",
      ctx_harn: "框架",
      ctx_prompt: "提示詞",
      ctx_mod: "模組",
      cmp_active_mains: "活躍主代理 (5h / 每週)",
      cmp_subagents: "子代理",
      cmp_skills: "活躍技能",
      cmp_plugins: "活躍外掛",
      cmp_recent_folders: "近期操作專案路徑",
      cmp_no_active: "目前無活躍主代理",
      cmp_no_folders: "暫無近期工作區路徑",
      cache_hit_label: "快取命中率",
      all_agents: "全部代理",
      pause_cot: "⏸ 暫停",
      resume_cot: "▶ 繼續",
      search_modules: "搜尋名稱或生態...",
      active_now: "即時執行中 (綠燈)",
      inactive_standby: "已安裝 · 閒置 (灰燈)",
      save_btn: "儲存",
      delete_btn: "刪除",
      save_settings: "儲存設定",
      sub_plans_heading: "訂閱方案覆寫 (可偵測時自動顯示)",
      plan_apply: "套用方案",
      total_short: "共",
      legend_cache: "快取讀取 (天藍)",
      legend_other: "其他 Token (綠色)",
      expand_short: "◩ 完整",
      payg_balance: "餘額",
      payg_reported_spend: "官方帳單",
      payg_local_est: "本機估算",
      payg_unconfigured: "尚未設定 Key",
      tf_7d_total: "7天總 Token",
      tf_7d_hit: "7天命中率",
      tf_7d_saved: "7天淨節省",
      local_7d_tok: "7天本機",
      local_meter_lbl: "本機實測",
      turns_unit: "輪",
      hook_connect_btn: "⚡ 一鍵連接官方%",
      hook_connected_lbl: "StatusLine 已連動",
      gemini_drawer_btn: "Gemini 獨立額度",
      gemini_drawer_note: "網頁版 Gemini 無本機紀錄；安裝並執行 Gemini CLI (~/.gemini/tmp) 後會於此摺疊區自動顯示。",
      help_title: "AgentPulse 介面圖解與啟用條件",
      help_tab_tour: "畫面標註導覽",
      help_tab_activation: "各代理啟用與統計條件",
      help_close: "關閉",
      guide_1_title: "① 品牌圖示與本機環境偵測",
      guide_1_desc: "自動偵測本機 Claude Code、Codex、Antigravity、Grok、Ollama 與 LM Studio（綠燈=已連線）。",
      guide_2_title: "② 綠色切換開關 · ? 指南 · ◧ 精簡視窗",
      guide_2_desc: "左右綠色滑塊切換 訂閱⇄API按量，點擊 ? 開啟8語指南，或縮放至最上層精簡浮動視窗。",
      guide_3_title: "③ 四大前沿卡片 + Gemini 摺疊區",
      guide_3_desc: "Claude Code、Codex、Antigravity（含 ▾ Gemini）、Grok。統一純白條：LIVE = 官方%，~EST = 本機推算剩餘 + 預測重設。",
      guide_4_title: "④ 核心 KPI 與 RAM / VRAM 雙層量表",
      guide_4_desc: "顯示今日 Token、天藍快取命中率與淨節省、迴圈警報與上下並列綠色 RAM/VRAM 量表。",
      guide_5_title: "⑤ 近期路徑與 3 視角 7 天圖表",
      guide_5_desc: "右上切換 命中率%·節省 / Token·成本 / 各代理佔比 三種實戰視圖。",
      guide_6_title: "⑥ 深度監控分頁",
      guide_6_desc: "主/子代理分欄、即時 CoT、每日成本表、本機 AI 記憶體、技能燈號與 DPAPI 金鑰庫。",
      act_claude_desc: "自動讀取 ~/.claude/projects 紀錄；點擊卡片 ⚡ 按鈕即可安全串接 statusLine 並保存 5h/7d 官方額度。",
      act_codex_desc: "執行一次 Codex 後，~/.codex/sessions 會自動提供官方 rate_limits 與 plan_type。",
      act_agy_desc: "從 ~/.gemini/antigravity/brain 統計本機 5h/7d Token；Gemini CLI 額度收合於下方 ▾ Gemini。",
      act_grok_desc: "安裝 Grok CLI (~/.grok) 或設定 xAI 金鑰即可啟用 Grok 卡片。",
      act_local_desc: "啟動 Ollama (:11434)、LM Studio (:1234) 等即自動偵測；啟用 SSE 代理 (:17421) 可輸出原生 CoT。",
      quota_not_reported: "未回報",
      quota_live_chip: "LIVE",
      quota_est_chip: "~EST",
      est_caps_title: "5h / 7d 預估基準上限 ($ USD API等值，選填)",
      apply_caps_btn: "儲存基準"
    }
  };

  const LANG_ORDER = ["en", "es", "ja", "ko", "mn", "ru", "zh-CN", "zh-TW"];
  const FAMILY_ORDER = ["Antigravity", "Claude", "Codex", "Grok", "Gemma", "Qwen"];
  const params = new URLSearchParams(location.search);
  const urlCompact = params.get("compact");
  const rawUrlLang = params.get("lang");
  const normLang = (v) => v === "zh" ? "zh-CN" : (I18N[v] ? v : "en");
  const urlLang = rawUrlLang ? normLang(rawUrlLang) : null;

  let snap = null;
  let lang = urlLang || "en";
  let compactMode = urlCompact === "1" || urlCompact === "true";
  let alwaysOnTop = false;
  let cotPaused = false;
  const rawUrlTview = params.get("tview");
  let trendView = ["eff", "vol", "agent"].includes(rawUrlTview) ? rawUrlTview : "eff"; // eff | vol | agent
  let geminiDrawerOpen = params.get("gdrawer") === "1" || params.get("gdrawer") === "true";
  let helpOpen = params.get("help") === "1" || params.get("help") === "true";
  let helpTab = params.get("htab") === "activation" ? "activation" : "tour"; // tour | activation
  let expandedCoT = new Set();
  let expandedRail = new Set();
  let expandedCtx = new Set();
  let bannerDismissed = false;
  let dirtyKeyInputs = new Set();
  let hostInitSynced = false;

  const $ = (id) => document.getElementById(id);
  const t = (k) => (I18N[lang] && I18N[lang][k]) || I18N.ko[k] || k;
  const esc = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", "\"": "&quot;", "'": "&#39;" }[c]));
  const fmtTok = (n) => {
    n = Number(n || 0);
    if (n >= 1e9) return (n / 1e9).toFixed(2) + "B";
    if (n >= 1e6) return (n / 1e6).toFixed(2) + "M";
    if (n >= 1e3) return (n / 1e3).toFixed(1) + "K";
    return String(n);
  };
  const fmtBytes = (b) => {
    b = Number(b || 0);
    if (b >= 1073741824) return (b / 1073741824).toFixed(2) + " GB";
    if (b >= 1048576) return (b / 1048576).toFixed(0) + " MB";
    return (b / 1024).toFixed(0) + " KB";
  };
  const fmtPct = (v) => {
    if (v == null) return "N/A";
    const pct = Number(v) * 100;
    if (pct > 99.9 && pct < 99.9999) return "99.9%";
    return Math.min(100, Math.max(0, pct)).toFixed(1) + "%";
  };
  const fmtUsd = (v) => v == null ? "—" : (v < 0 ? "-$" + Math.abs(v).toFixed(3) : "$" + Number(v).toFixed(3));
  const LOCALES = {
    en: "en-US", es: "es-ES", ja: "ja-JP", ko: "ko-KR",
    mn: "mn-MN", ru: "ru-RU", "zh-CN": "zh-CN", "zh-TW": "zh-TW"
  };
  const fmtClock = (iso, withSeconds = false) => {
    if (!iso) return "";
    try {
      return new Date(iso).toLocaleTimeString(LOCALES[lang] || "en-US", {
        hour: "2-digit",
        minute: "2-digit",
        ...(withSeconds ? { second: "2-digit" } : {}),
        hour12: false
      });
    } catch { return ""; }
  };
  const fmtResetTime = (iso) => {
    if (!iso) return "";
    try {
      const dt = new Date(iso);
      const diffHours = (dt.getTime() - Date.now()) / 3600000;
      const hm = fmtClock(iso, false);
      if (diffHours > 18) {
        const mm = String(dt.getMonth() + 1).padStart(2, "0");
        const dd = String(dt.getDate()).padStart(2, "0");
        return `${mm}/${dd} ${hm}`;
      }
      return hm;
    } catch { return ""; }
  };
  const fmtRelTime = (iso) => {
    if (!iso) return "";
    const sec = Math.max(0, Math.floor((Date.now() - new Date(iso).getTime()) / 1000));
    if (sec < 60) return `${sec}s`;
    if (sec < 3600) return `${Math.floor(sec / 60)}m`;
    if (sec < 86400) return `${Math.floor(sec / 3600)}h`;
    return `${Math.floor(sec / 86400)}d`;
  };

  function postHostMessage(obj) {
    try {
      if (window.chrome?.webview?.postMessage) window.chrome.webview.postMessage(obj);
    } catch { }
  }

  function applyCompactClass() {
    document.body.classList.toggle("compact-mode", compactMode);
    const shell = $("compactShell");
    if (shell) shell.classList.toggle("hidden", !compactMode);
  }

  if (window.chrome?.webview?.addEventListener) {
    window.chrome.webview.addEventListener("message", (ev) => {
      try {
        const msg = typeof ev.data === "string" ? JSON.parse(ev.data) : ev.data;
        if (msg?.type === "hostState") {
          compactMode = !!msg.compact;
          alwaysOnTop = !!msg.topMost;
          applyCompactClass();
          renderAll();
        }
      } catch { }
    });
  }

  document.querySelectorAll(".tab-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      document.querySelectorAll(".tab-btn").forEach((b) => {
        b.classList.remove("active");
        b.setAttribute("aria-selected", "false");
      });
      document.querySelectorAll(".tab-panel").forEach((p) => p.classList.remove("active"));
      btn.classList.add("active");
      btn.setAttribute("aria-selected", "true");
      $("tab-" + btn.dataset.tab).classList.add("active");
    });
  });

  document.querySelectorAll(".trend-tab").forEach((btn) => {
    btn.addEventListener("click", () => {
      trendView = btn.dataset.tview || "eff";
      document.querySelectorAll(".trend-tab").forEach((b) => b.classList.toggle("active", b === btn));
      if (snap) renderRecentWorkspacesAndTrend();
    });
  });

  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && helpOpen) {
      helpOpen = false;
      renderHelpModal();
      return;
    }
    if (e.ctrlKey && e.shiftKey && e.key.toLowerCase() === "m") {
      e.preventDefault();
      updateSettings({ PrivacyMask: !snap?.Settings?.PrivacyMask });
    }
  });

  $("bsSub").onclick = () => {
    if (snap?.Settings?.BillingMode !== "Subscription")
      updateSettings({ BillingMode: "Subscription" });
  };
  $("bsApi").onclick = () => {
    if (snap?.Settings?.BillingMode !== "ApiPayg")
      updateSettings({ BillingMode: "ApiPayg" });
  };
  $("btnPrivacyMask").onclick = () => updateSettings({ PrivacyMask: !snap?.Settings?.PrivacyMask });
  $("langSelect").onchange = (e) => {
    lang = normLang(e.target.value);
    updateSettings({ Language: lang });
  };
  $("btnHelpGuide").onclick = () => {
    helpOpen = !helpOpen;
    renderHelpModal();
  };
  $("btnCompactMode").onclick = () => toggleCompact(true);
  $("btnPauseCot").onclick = () => {
    cotPaused = !cotPaused;
    $("btnPauseCot").textContent = cotPaused ? t("resume_cot") : t("pause_cot");
    $("btnPauseCot").classList.toggle("active", cotPaused);
  };
  $("btnToggleProxy").onclick = () => updateSettings({ LocalTapProxyEnabled: !snap?.Settings?.LocalTapProxyEnabled });
  $("moduleFilterInput").oninput = () => renderModules();
  $("cotAgentFilter").onchange = () => renderCoTStream();

  function toggleCompact(nextCompact) {
    compactMode = !!nextCompact;
    applyCompactClass();
    postHostMessage({ type: "setCompact", compact: compactMode });
    if (snap) updateSettings({ CompactMode: compactMode });
    renderAll();
  }

  async function updateSettings(patch) {
    if (!snap) return;
    const next = { ...snap.Settings, ...patch };
    const r = await fetch("/api/settings", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(next)
    });
    if (r.ok) await fetchSnapshot();
  }

  async function fetchSnapshot() {
    const r = await fetch("/api/snapshot");
    if (r.ok) {
      snap = await r.json();
      if (!hostInitSynced) {
        hostInitSynced = true;
        if (!urlCompact && snap.Settings?.CompactMode) {
          compactMode = true;
          postHostMessage({ type: "setCompact", compact: true });
        }
        if (snap.Settings?.AlwaysOnTop) {
          alwaysOnTop = true;
          postHostMessage({ type: "setAlwaysOnTop", topMost: true });
        }
      }
      renderAll();
    }
  }

  function applyTranslations() {
    document.documentElement.lang = lang;
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      el.textContent = t(el.dataset.i18n);
    });
    const mFilter = $("moduleFilterInput");
    if (mFilter) mFilter.placeholder = t("search_modules");
    const langSel = $("langSelect");
    if (langSel && document.activeElement !== langSel) langSel.value = lang;
    $("btnCompactMode").textContent = compactMode ? t("expand_btn") : t("compact_btn");
    $("btnPauseCot").textContent = cotPaused ? t("resume_cot") : t("pause_cot");
    if (helpOpen) renderHelpModal();
  }

  function renderQuotaWindowRow(label, w, compact = false, localTokens = 0, localTurns = 0) {
    const state = w?.State || "disconnected";
    if ((state === "active" || state === "estimated") && w.UsedPercent != null) {
      const isEst = state === "estimated" || !!w.IsEstimated;
      const rem = w.RemainingPercent != null ? w.RemainingPercent : Math.max(0, 100 - w.UsedPercent);
      const chip = `<span class="qt-status-tag ${isEst ? "est" : "live"}">${isEst ? t("quota_est_chip") : t("quota_live_chip")}</span>`;
      const tilde = isEst ? "~" : "";
      const resetPrefix = isEst ? "≈" : "";
      const resetStr = w.ResetsAtUtc
        ? (compact ? ` · ${resetPrefix}${fmtResetTime(w.ResetsAtUtc)}` : ` · ${t("quota_reset")} ${resetPrefix}${fmtResetTime(w.ResetsAtUtc)}`)
        : (w.Detail ? ` · ${esc(w.Detail)}` : "");
      const metaText = compact
        ? `${tilde}${t("quota_remaining")} ${rem.toFixed(0)}% <span class="muted">(${tilde}${w.UsedPercent.toFixed(0)}%${resetStr})</span>`
        : `${tilde}${t("quota_remaining")} ${rem.toFixed(1)}% <span class="muted">(${t("quota_used")} ${tilde}${w.UsedPercent.toFixed(1)}%${resetStr})</span>`;
      const tip = [
        w.Source || "",
        w.Detail || "",
        w.ApiEqUsd != null ? `API-eq ~$${Number(w.ApiEqUsd).toFixed(2)}` : "",
        localTokens > 0 ? `${fmtTok(localTokens)} tok` : "",
        localTurns > 0 ? `${localTurns} ${t("turns_unit")}` : ""
      ].filter(Boolean).join(" · ");
      return `
        <div class="qt-row" title="${esc(tip)}">
          <div class="qt-meta-top">
            <span class="qt-lbl">${esc(label)}</span>
            ${chip}
          </div>
          <div class="qt-val">${metaText}</div>
          <div class="qt-track"><div class="qt-fill-sub ${isEst ? "is-est" : ""}" style="width:${Math.min(100, Math.max(0, rem)).toFixed(1)}%"></div></div>
        </div>`;
    }
    const statusText = state === "no_limit"
      ? t("quota_no_limit")
      : state === "not_reported"
        ? t("quota_not_reported")
        : state === "waiting"
          ? t("quota_waiting")
          : t("quota_disconnected");
    const subLine = localTokens > 0 ? `${fmtTok(localTokens)} tok (${localTurns} ${t("turns_unit")})` : "—";
    return `
      <div class="qt-row">
        <div class="qt-meta-top">
          <span class="qt-lbl">${esc(label)}</span>
          <span class="qt-status-tag">${esc(statusText)}</span>
        </div>
        <div class="qt-val is-muted">${esc(subLine)}</div>
        <div class="qt-track off"></div>
      </div>`;
  }

  function renderAll() {
    if (!snap) return;
    if (!urlLang) {
      lang = normLang(snap.Settings?.Language);
    }
    applyCompactClass();
    applyTranslations();

    if (compactMode) {
      renderCompactShell();
      return;
    }

    const s = snap.Settings || {};
    const isPayg = s.BillingMode === "ApiPayg";
    $("appVerBadge").textContent = "v" + esc(snap.AppVersion || "1.1.0");
    $("hostMeta").textContent = `${esc(snap.HostName)} · ${snap.IsPortableMode ? "Portable" : "LocalAppData"} · ${fmtClock(snap.GeneratedAtUtc, true)}`;

    const bs = $("billingSwitch");
    bs.dataset.billing = isPayg ? "ApiPayg" : "Subscription";
    $("bsSub").classList.toggle("active", !isPayg);
    $("bsApi").classList.toggle("active", isPayg);
    $("bsSub").setAttribute("aria-checked", String(!isPayg));
    $("bsApi").setAttribute("aria-checked", String(isPayg));

    $("btnPrivacyMask").textContent = s.PrivacyMask ? t("mask_on") : t("mask_off");
    $("btnPrivacyMask").classList.toggle("active", !!s.PrivacyMask);

    $("discoveryStrip").innerHTML = (snap.Discoveries || []).map((d) =>
      `<span class="disc-chip ${d.Detected ? "on" : ""}" title="${esc(d.Detail)}"><i class="led ${d.Detected ? "on" : "off"}"></i>${esc(d.Name)}</span>`
    ).join("");

    renderQuotaTopStrip();

    const ob = $("onboardingBanner");
    if (!bannerDismissed && (!snap.Sessions || snap.Sessions.length === 0)) {
      ob.classList.remove("hidden");
      ob.innerHTML = `
        <div>
          <strong>AgentPulse</strong> · 100% Local Read-Only Telemetry (Zero Cloud OAuth Scraping).
        </div>
        <div class="inline-actions">
          <button class="pill-btn" id="btnDismissOb">OK</button>
        </div>`;
      $("btnDismissOb").onclick = () => { bannerDismissed = true; ob.classList.add("hidden"); };
    } else {
      ob.classList.add("hidden");
    }

    renderKpis();
    renderRecentWorkspacesAndTrend();
    renderMainAndSubagents();
    if (!cotPaused) renderCoTStream();
    renderCacheTab();
    renderLocalTab();
    renderModules();
    renderKeysAndSettings();
  }

  function renderQuotaTopStrip() {
    const isPayg = snap.Settings?.BillingMode === "ApiPayg";
    if (isPayg) {
      const balances = snap.ApiBalances || [];
      $("quotaTopStrip").innerHTML = balances.map((b) => {
        const hasKey = !!b.HasConfiguredKey;
        const pct = (b.ManualBudgetUsd && b.ManualBudgetUsd > 0 && b.PeriodSpendUsd != null)
          ? Math.min(100, Math.max(0, (b.PeriodSpendUsd / b.ManualBudgetUsd) * 100))
          : 0;
        const reportedText = b.PeriodSpendUsd != null ? fmtUsd(b.PeriodSpendUsd) : t("quota_waiting");
        const balText = b.RemainingBalanceUsd != null ? fmtUsd(b.RemainingBalanceUsd) : "—";
        const localEst = b.EstimatedLocalSpendUsd != null ? fmtUsd(b.EstimatedLocalSpendUsd) : "—";
        return `
          <article class="payg-top-card ${hasKey ? "is-configured" : ""}">
            <div class="qt-head">
              <span class="qt-name"><i class="led ${hasKey ? "on" : "off"}"></i>${esc(b.DisplayName)}</span>
              <span class="qt-tier">${hasKey ? esc(b.CapabilityTier) : t("payg_unconfigured")}</span>
            </div>
            <div class="payg-nums">
              <span>${t("payg_balance")}: <b>${balText}</b></span>
              <span>${t("payg_reported_spend")}: <b style="color:var(--green)">${reportedText}</b></span>
            </div>
            <div class="qt-track"><div class="progress-fill" style="width:${pct.toFixed(1)}%"></div></div>
            <div class="payg-sub">
              <span>${t("payg_local_est")}: ${localEst}</span>
              <span>${b.ManualBudgetUsd ? `Budget ${fmtUsd(b.ManualBudgetUsd)}` : esc(b.Status)}</span>
            </div>
          </article>`;
      }).join("");
      return;
    }

    const cards = snap.AgentQuotas || [];
    const gem = snap.GeminiSubQuota;
    $("quotaTopStrip").innerHTML = cards.map((q) => {
      const cls = !q.IsConnected ? "is-disconnected" : q.IsActiveNow ? "is-active" : "";
      const led = !q.IsConnected ? "off" : q.IsActiveNow ? "on pulse-led" : "sky";
      const obs = q.QuotaObservedAtUtc ? ` · ${fmtClock(q.QuotaObservedAtUtc)}` : "";
      const tierBadge = q.PlanTier
        ? `<span class="qt-tier">${esc(q.PlanTier)} · ${q.IsConnected ? t("connected_badge") : t("disconnected_badge")}${obs}</span>`
        : `<span class="qt-tier">${q.IsConnected ? t("connected_badge") : t("disconnected_badge")}${obs}</span>`;

      let footerHtml = `<div class="qt-footer"><div class="qt-footer-note"><span>${esc(q.IsConnected ? "JSONL · Auto-sync" : "~/.grok · Auto-watch")}</span></div></div>`;
      if (q.AgentId === "claude" && q.SupportsOneClickHook) {
        footerHtml = q.HookConfigured
          ? `<div class="qt-footer"><div class="qt-footer-note" style="color:var(--green)">✓ ${t("hook_connected_lbl")}</div></div>`
          : `<div class="qt-footer"><button type="button" class="hook-mini-btn" id="btnConnectClaudeHook">${t("hook_connect_btn")}</button></div>`;
      } else if (q.AgentId === "codex") {
        footerHtml = `<div class="qt-footer"><div class="qt-footer-note"><span>~/.codex/sessions · Auto</span></div></div>`;
      } else if (q.AgentId === "antigravity" && gem) {
        footerHtml = `
          <div class="qt-footer">
            <button type="button" class="gemini-drawer-toggle" id="btnToggleGeminiDrawer">
              <span><i class="led ${gem.IsConnected ? "on" : "off"}" style="margin-right:5px"></i>${t("gemini_drawer_btn")}</span>
              <span>${geminiDrawerOpen ? "▴" : "▾"}</span>
            </button>
            ${geminiDrawerOpen ? `
              <div class="gemini-drawer-panel">
                ${gem.IsConnected
                  ? `${renderQuotaWindowRow(t("quota_5h"), gem.FiveHour, false, gem.Local5hTokens, gem.Local5hTurns)}
                     ${renderQuotaWindowRow(t("quota_7d"), gem.Weekly, false, gem.Local7dTokens, gem.Local7dTurns)}`
                  : `<div class="muted" style="font-size:11px;line-height:1.45">${esc(t("gemini_drawer_note"))}</div>`}
              </div>` : ""}
          </div>`;
      }

      return `
        <article class="quota-top-card ${cls}">
          <div class="qt-head">
            <span class="qt-name"><i class="led ${led}"></i>${esc(q.DisplayName)}</span>
            ${tierBadge}
          </div>
          ${renderQuotaWindowRow(t("quota_5h"), q.FiveHour, false, q.Local5hTokens || 0, q.Local5hTurns || 0)}
          ${renderQuotaWindowRow(t("quota_7d"), q.Weekly, false, q.Local7dTokens || 0, q.Local7dTurns || 0)}
          ${footerHtml}
        </article>`;
    }).join("");

    const hookBtnEl = $("btnConnectClaudeHook");
    if (hookBtnEl) {
      hookBtnEl.onclick = async () => {
        hookBtnEl.disabled = true;
        const r = await fetch("/api/hooks/claude/install", { method: "POST" });
        if (r.ok) await fetchSnapshot();
        else hookBtnEl.disabled = false;
      };
    }
    const gemBtnEl = $("btnToggleGeminiDrawer");
    if (gemBtnEl) {
      gemBtnEl.onclick = () => {
        geminiDrawerOpen = !geminiDrawerOpen;
        renderQuotaTopStrip();
      };
    }
  }

  function renderCompactShell() {
    const hw = snap.SystemHardware || {};
    const ramUsedGb = (Number(hw.RamUsedMb || 0) / 1024).toFixed(1);
    const ramTotGb = (Number(hw.RamTotalMb || 0) / 1024).toFixed(1);
    const ramPct = hw.RamUsedPercent ?? (hw.RamTotalMb > 0 ? Math.min(100, hw.RamUsedMb * 100 / hw.RamTotalMb) : 0);

    const vramUsedGb = (Number(hw.VramUsedMb || 0) / 1024).toFixed(1);
    const vramTotGb = Number(hw.VramTotalMb || 0) > 0 ? (Number(hw.VramTotalMb) / 1024).toFixed(1) : "—";
    const vramPct = hw.VramUsedPercent ?? (hw.VramTotalMb > 0 ? Math.min(100, hw.VramUsedMb * 100 / hw.VramTotalMb) : 0);

    const hitRate = fmtPct(snap.TodayCacheHitRate);
    const hitBarW = snap.TodayCacheHitRate != null ? Math.min(100, Math.max(0, snap.TodayCacheHitRate * 100)).toFixed(1) : "0";
    const isPayg = snap.Settings?.BillingMode === "ApiPayg";

    const quotas = snap.AgentQuotas || [];
    const activeMains = (snap.Sessions || []).filter((s) => s.Role !== "subagent" && s.IsCurrentlyActive);
    const activeQuotaCards = [];
    const seenIds = new Set();
    for (const s of activeMains) {
      const q = quotas.find((x) => x.AgentId.toLowerCase() === (s.AgentKind || "").toLowerCase());
      const key = q ? q.AgentId : s.SessionId;
      if (seenIds.has(key)) continue;
      seenIds.add(key);
      if (q) {
        activeQuotaCards.push({ title: q.DisplayName, tier: q.PlanTier || s.Model, five: q.FiveHour, week: q.Weekly, l5: q.Local5hTokens, l7: q.Local7dTokens, t5: q.Local5hTurns, t7: q.Local7dTurns, live: true });
      } else {
        activeQuotaCards.push({
          title: s.DisplayName,
          tier: s.Model || s.Family,
          five: { State: "not_reported" },
          week: { State: "not_reported" },
          l5: s.TotalInputTokens + s.OutputTokens, l7: s.TotalInputTokens + s.OutputTokens, t5: s.TurnCount, t7: s.TurnCount, live: true
        });
      }
    }
    if (activeQuotaCards.length === 0) {
      for (const q of quotas.filter((x) => x.IsConnected)) {
        activeQuotaCards.push({ title: q.DisplayName, tier: q.PlanTier, five: q.FiveHour, week: q.Weekly, l5: q.Local5hTokens, l7: q.Local7dTokens, t5: q.Local5hTurns, t7: q.Local7dTurns, live: q.IsActiveNow });
      }
    }

    const recentWs = (snap.RecentWorkspaces || []).slice(0, 5);
    const paygBanner = isPayg
      ? `<div class="cmp-sec-title" style="padding:4px 6px;background:var(--bg-2);border-radius:6px;border:1px solid #2A4A36"><span style="color:var(--green)">${t("billing_api_short")}</span><b style="color:var(--fg-0);font-family:var(--mono)">${fmtUsd(snap.TodayCostUsd)}</b></div>`
      : "";

    $("compactShell").innerHTML = `
      <div class="cmp-header">
        <div class="cmp-title">
          <img src="/icon.svg" width="18" height="18" style="flex-shrink:0" alt="AgentPulse" />
          <span>AgentPulse</span>
          <span class="badge-ver">v${esc(snap.AppVersion || "1.1.0")}</span>
          <span class="qt-tier">${isPayg ? "PAYG" : "SUB"}</span>
        </div>
        <div class="cmp-actions">
          <button class="cmp-btn ${alwaysOnTop ? "active" : ""}" id="btnCmpPin">${t("pin_btn")}</button>
          <button class="cmp-btn" id="btnCmpLang">${lang.toUpperCase()}</button>
          <button class="cmp-btn active" id="btnExpandCompact">${t("expand_short")}</button>
        </div>
      </div>

      ${paygBanner}

      <div class="cmp-hw-strip">
        <div class="cmp-hw-item">
          <div class="cmp-hw-meta"><span>RAM</span><b>${ramUsedGb} / ${ramTotGb} GB (${Number(ramPct).toFixed(0)}%)</b></div>
          <div class="cmp-micro-track"><div class="cmp-micro-fill-green" style="width:${Number(ramPct).toFixed(1)}%"></div></div>
        </div>
        <div class="cmp-hw-item">
          <div class="cmp-hw-meta"><span>VRAM</span><b>${vramUsedGb} / ${vramTotGb} GB (${Number(vramPct).toFixed(0)}%)</b></div>
          <div class="cmp-micro-track"><div class="cmp-micro-fill-green" style="width:${Number(vramPct).toFixed(1)}%"></div></div>
        </div>
      </div>

      <div class="cmp-cache-card">
        <div class="cmp-cache-meta">
          <span class="cmp-cache-title">${t("cache_hit_label")}</span>
          <span class="cmp-cache-val">${hitRate} <span class="muted">(${fmtUsd(snap.TodayNetSavingsUsd)})</span></span>
        </div>
        <div class="cmp-cache-track"><div class="cmp-cache-fill-sky" style="width:${hitBarW}%"></div></div>
      </div>

      <div class="cmp-section">
        <div class="cmp-sec-title"><span>${t("cmp_active_mains")}</span><span>${activeMains.length > 0 && activeQuotaCards.length !== activeMains.length ? `${activeQuotaCards.length} (${activeMains.length} live)` : activeQuotaCards.length}</span></div>
        ${activeQuotaCards.length === 0
          ? `<div class="muted">${t("cmp_no_active")}</div>`
          : activeQuotaCards.map((item) => `
            <div class="cmp-agent-item">
              <div class="cmp-agent-head">
                <span class="cmp-agent-name"><i class="led ${item.live ? "on pulse-led" : "sky"}"></i><span>${esc(item.title)}</span></span>
                ${item.tier ? `<span class="qt-tier" title="${esc(item.tier)}">${esc(item.tier)}</span>` : ""}
              </div>
              ${renderQuotaWindowRow(t("quota_5h"), item.five, true, item.l5 || 0, item.t5 || 0)}
              ${renderQuotaWindowRow(t("quota_7d"), item.week, true, item.l7 || 0, item.t7 || 0)}
            </div>`).join("")}
      </div>

      <div class="cmp-counts-grid">
        <div class="cmp-count-tile">
          <span class="cmp-count-lbl"><i class="led ${snap.ActiveSubagentsCount > 0 ? "on" : "off"}"></i>${t("cmp_subagents")}</span>
          <span class="cmp-count-num">${snap.ActiveSubagentsCount}</span>
          <span class="cmp-count-sub">LIVE</span>
        </div>
        <div class="cmp-count-tile">
          <span class="cmp-count-lbl"><i class="led ${snap.ActiveSkillsCount > 0 ? "on" : "off"}"></i>${t("cmp_skills")}</span>
          <span class="cmp-count-num">${snap.ActiveSkillsCount}</span>
          <span class="cmp-count-sub">/ ${t("total_short")} ${snap.TotalSkillsCount || 0}</span>
        </div>
        <div class="cmp-count-tile">
          <span class="cmp-count-lbl"><i class="led ${snap.ActivePluginsCount > 0 ? "on" : "off"}"></i>${t("cmp_plugins")}</span>
          <span class="cmp-count-num">${snap.ActivePluginsCount}</span>
          <span class="cmp-count-sub">/ ${t("total_short")} ${snap.TotalPluginsCount || 0}</span>
        </div>
      </div>

      <div class="cmp-section">
        <div class="cmp-sec-title"><span>${t("cmp_recent_folders")}</span><span>${recentWs.length}</span></div>
        <div class="cmp-ws-list">
          ${recentWs.length === 0
            ? `<div class="muted">${t("cmp_no_folders")}</div>`
            : recentWs.map((w) => `
              <div class="cmp-ws-row">
                <span class="cmp-ws-path" title="${esc(w.RoomOrFolder)}">${esc(w.RoomOrFolder)}</span>
                <span class="cmp-ws-agent">${esc(w.AgentName || w.Family)} · ${fmtRelTime(w.LastTouchedUtc)}</span>
              </div>`).join("")}
        </div>
      </div>`;

    $("btnExpandCompact").onclick = () => toggleCompact(false);
    $("btnCmpPin").onclick = () => {
      alwaysOnTop = !alwaysOnTop;
      postHostMessage({ type: "setAlwaysOnTop", topMost: alwaysOnTop });
      if (snap) updateSettings({ AlwaysOnTop: alwaysOnTop });
      renderCompactShell();
    };
    $("btnCmpLang").onclick = () => {
      lang = LANG_ORDER[(LANG_ORDER.indexOf(lang) + 1) % LANG_ORDER.length];
      updateSettings({ Language: lang });
      renderCompactShell();
    };
  }

  function renderKpis() {
    const isPayg = snap.Settings?.BillingMode === "ApiPayg";
    const costLabel = isPayg ? `${t("cost_actual")}: ${fmtUsd(snap.TodayCostUsd)}` : `${t("cost_eq")}: ${fmtUsd(snap.TodayCostUsd)}`;
    const totIn = snap.TodayInputTokens || 0;
    const readPct = totIn > 0 ? (snap.TodayCacheReadTokens * 100 / totIn) : 0;
    const otherPct = Math.max(0, 100 - readPct);

    const hw = snap.SystemHardware || {};
    const ramUsedGb = (Number(hw.RamUsedMb || 0) / 1024).toFixed(1);
    const ramTotGb = (Number(hw.RamTotalMb || 0) / 1024).toFixed(0);
    const ramPct = hw.RamUsedPercent ?? (hw.RamTotalMb > 0 ? (hw.RamUsedMb * 100 / hw.RamTotalMb) : 0);
    const vramUsedGb = (Number(hw.VramUsedMb || 0) / 1024).toFixed(1);
    const vramTotGb = Number(hw.VramTotalMb || 0) > 0 ? (Number(hw.VramTotalMb) / 1024).toFixed(0) : "—";
    const vramPct = hw.VramUsedPercent ?? (hw.VramTotalMb > 0 ? (hw.VramUsedMb * 100 / hw.VramTotalMb) : 0);

    $("kpiGrid").innerHTML = `
      <div class="kpi-card">
        <div class="kpi-label">${t("kpi_today_tokens")}</div>
        <div class="kpi-value">${fmtTok(snap.TodayTotalTokens)}</div>
        <div class="kpi-sub">In ${fmtTok(snap.TodayInputTokens)} · Out ${fmtTok(snap.TodayOutputTokens)} · Reason ${fmtTok(snap.TodayReasoningTokens)}</div>
      </div>
      <div class="kpi-card">
        <div class="kpi-label">${t("kpi_cache_hit")}</div>
        <div class="kpi-value" style="color:var(--sky)">${fmtPct(snap.TodayCacheHitRate)}</div>
        <div class="progress-track" style="margin:6px 0">
          <div class="seg-cache" style="width:${readPct.toFixed(1)}%"></div>
          <div class="seg-uncached" style="width:${otherPct.toFixed(1)}%"></div>
        </div>
        <div class="kpi-sub">${t("net_saved")}: <b>${fmtUsd(snap.TodayNetSavingsUsd)}</b> · ${costLabel}</div>
      </div>
      <div class="kpi-card">
        <div class="kpi-label">${t("kpi_active_agents")}</div>
        <div class="kpi-value">${snap.ActiveMainAgentsCount} <span class="muted">/ Sub ${snap.ActiveSubagentsCount}</span></div>
        <div class="kpi-sub">
          ${snap.LoopAlertCount > 0 ? `<span class="badge b-crit">⚠ ${t("loop_warn")} ${snap.LoopAlertCount}</span>` : `<span class="badge b-active"><i class="led on"></i>${t("loop_ok")}</span>`}
          <span class="badge b-idle">Skills ${snap.ActiveSkillsCount}/${snap.TotalSkillsCount}</span>
        </div>
      </div>
      <div class="kpi-card">
        <div class="kpi-label">${t("kpi_local_mem")}</div>
        <div class="kpi-hw-stack">
          <div class="kpi-hw-row">
            <div class="kpi-hw-meta"><span>RAM</span><b>${ramUsedGb} / ${ramTotGb} GB (${Number(ramPct).toFixed(0)}%)</b></div>
            <div class="kpi-hw-track"><div class="kpi-hw-fill" style="width:${Math.min(100, Number(ramPct)).toFixed(1)}%"></div></div>
          </div>
          <div class="kpi-hw-row">
            <div class="kpi-hw-meta"><span>VRAM</span><b>${vramUsedGb} / ${vramTotGb} GB (${Number(vramPct).toFixed(0)}%)</b></div>
            <div class="kpi-hw-track"><div class="kpi-hw-fill" style="width:${Math.min(100, Number(vramPct)).toFixed(1)}%"></div></div>
          </div>
        </div>
        <div class="kpi-sub">Models ${(snap.LocalModels || []).length}</div>
      </div>`;
  }

  function renderRecentWorkspacesAndTrend() {
    const ws = snap.RecentWorkspaces || [];
    $("recentWsHint").textContent = `${ws.length}`;
    $("recentWorkspacesList").innerHTML = ws.length === 0
      ? `<div class="muted">${t("cmp_no_folders")}</div>`
      : ws.map((w) => `
        <div class="ws-row">
          <div class="ws-main">
            <span class="ws-folder" title="${esc(w.RoomOrFolder)}">${esc(w.RoomOrFolder)}</span>
            <span class="ws-meta">${esc(w.AgentName)} · ${esc(w.AppSurface)}</span>
          </div>
          <span class="ws-time">${fmtRelTime(w.LastTouchedUtc)}</span>
        </div>`).join("");

    const trend = snap.DailyTrend || [];
    $("trendViewTabs")?.querySelectorAll(".trend-tab").forEach((b) => {
      b.classList.toggle("active", b.dataset.tview === trendView);
    });
    $("weeklySummaryText").textContent = `${fmtTok(snap.WeeklyTotalTokens)} · ${fmtPct(snap.WeeklyCacheHitRate)} · ${fmtUsd(snap.WeeklyNetSavingsUsd)}`;

    if (trendView === "eff") {
      $("weeklyLegend").innerHTML = `
        <span class="leg-item"><i class="leg-swatch" style="background:var(--gauge-cache)"></i>${t("cache_hit_label")} (0–100%)</span>
        <span class="leg-item" style="color:var(--green)">${t("net_saved")} ($)</span>`;
      $("weeklyChart").className = "bar-chart";
      $("weeklyChart").innerHTML = trend.map((d) => {
        const hitPct = d.CacheHitRate != null ? Math.min(100, Math.max(0, d.CacheHitRate * 100)) : null;
        const tot = d.CacheRead + d.CacheWrite + d.UncachedInput + d.OutputTokens;
        const lblTop = hitPct != null ? fmtPct(d.CacheHitRate) : "—";
        const savTxt = tot > 0 ? (d.NetSavingsUsd >= 0 ? `+$${d.NetSavingsUsd.toFixed(0)}` : `-$${Math.abs(d.NetSavingsUsd).toFixed(0)}`) : "—";
        return `
          <div class="bar-col" title="${d.Date}\nHit Rate: ${lblTop}\nTokens: ${fmtTok(tot)}\nCost: ${fmtUsd(d.CostUsd)}\nNet Saved: ${fmtUsd(d.NetSavingsUsd)}">
            <div class="bar-val" style="color:${hitPct != null ? "var(--sky)" : "var(--fg-3)"}">${lblTop}</div>
            <div class="bar-stack">
              ${hitPct != null ? `<div class="seg-cache" style="height:${Math.max(2, hitPct).toFixed(1)}%"></div>` : ""}
            </div>
            <div class="bar-lbl">${d.Date.slice(5)}</div>
            <div class="bar-val" style="color:${d.NetSavingsUsd > 0 ? "var(--green)" : "var(--fg-3)"}">${savTxt}</div>
          </div>`;
      }).join("");
    } else if (trendView === "vol") {
      $("weeklyLegend").innerHTML = `
        <span class="leg-item"><i class="leg-swatch" style="background:var(--gauge-cache)"></i>${t("legend_cache")}</span>
        <span class="leg-item"><i class="leg-swatch" style="background:var(--gauge-other)"></i>${t("legend_other")} (√ scale)</span>`;
      const maxSqrt = Math.max(1, ...trend.map((d) => Math.sqrt(d.UncachedInput + d.CacheRead + d.CacheWrite + d.OutputTokens)));
      $("weeklyChart").className = "bar-chart";
      $("weeklyChart").innerHTML = trend.map((d) => {
        const tot = d.CacheRead + d.CacheWrite + d.UncachedInput + d.OutputTokens;
        const barFrac = tot > 0 ? Math.sqrt(tot) / maxSqrt : 0;
        const totalH = Math.round(barFrac * 100);
        const crFrac = tot > 0 ? d.CacheRead / tot : 0;
        const crH = Math.round(totalH * crFrac);
        const otherH = Math.max(0, totalH - crH);
        const costTxt = tot > 0 ? `$${d.CostUsd.toFixed(1)}` : "—";
        return `
          <div class="bar-col" title="${d.Date}\nTotal: ${fmtTok(tot)}\nCache Read: ${fmtTok(d.CacheRead)}\nCost: ${fmtUsd(d.CostUsd)}">
            <div class="bar-val">${fmtTok(tot)}</div>
            <div class="bar-stack">
              <div class="seg-cache" style="height:${crH}%"></div>
              <div class="seg-other" style="height:${otherH}%"></div>
            </div>
            <div class="bar-lbl">${d.Date.slice(5)}</div>
            <div class="bar-val">${costTxt}</div>
          </div>`;
      }).join("");
    } else {
      $("weeklyLegend").innerHTML = `
        <span class="leg-item"><i class="leg-swatch" style="background:var(--gauge-other)"></i>${t("trend_tab_agent")}</span>
        <span class="leg-item"><i class="leg-swatch" style="background:var(--gauge-cache)"></i>${t("cache_hit_label")}</span>`;
      const agAgg = new Map();
      const mapName = (k) => ({ claude: "Claude Code", codex: "Codex", antigravity: "Antigravity", grok: "Grok", gemini: "Gemini", ollama: "Local AI", lmstudio: "Local AI" }[k.toLowerCase()] || k);
      for (const d of trend) {
        for (const [k, st] of Object.entries(d.ByAgent || {})) {
          const nm = mapName(k);
          const cur = agAgg.get(nm) || { name: nm, tokens: 0, cr: 0, elig: 0, cost: 0, sav: 0 };
          cur.tokens += st.Tokens || 0;
          cur.cr += st.CacheRead || 0;
          cur.elig += st.CacheEligibleInput || 0;
          cur.cost += st.CostUsd || 0;
          cur.sav += st.NetSavingsUsd || 0;
          agAgg.set(nm, cur);
        }
      }
      const rows = [...agAgg.values()].filter((x) => x.tokens > 0).sort((a, b) => b.tokens - a.tokens);
      const sumTok = Math.max(1, rows.reduce((s, r) => s + r.tokens, 0));
      $("weeklyChart").className = "agent-share-list";
      $("weeklyChart").innerHTML = rows.length === 0
        ? `<div class="muted">—</div>`
        : rows.slice(0, 5).map((r) => {
          const sharePct = (r.tokens * 100 / sumTok).toFixed(1);
          const hit = r.elig > 0 && r.elig >= r.cr ? fmtPct(r.cr / r.elig) : "N/A";
          return `
            <div class="ag-share-row">
              <div class="ag-share-meta">
                <b>${esc(r.name)}</b>
                <span class="ag-share-nums">${fmtTok(r.tokens)} (${sharePct}%) · <span style="color:var(--sky)">${hit}</span> · ${fmtUsd(r.cost)}</span>
              </div>
              <div class="progress-track"><div class="progress-fill" style="width:${sharePct}%"></div></div>
            </div>`;
        }).join("");
    }

    $("weeklyFooter").innerHTML = `
      <div class="tf-cell"><span class="tf-lbl">${t("tf_7d_total")}</span><span class="tf-val">${fmtTok(snap.WeeklyTotalTokens)}</span></div>
      <div class="tf-cell"><span class="tf-lbl">${t("tf_7d_hit")}</span><span class="tf-val" style="color:var(--sky)">${fmtPct(snap.WeeklyCacheHitRate)}</span></div>
      <div class="tf-cell"><span class="tf-lbl">${t("tf_7d_saved")}</span><span class="tf-val" style="color:var(--green)">${fmtUsd(snap.WeeklyNetSavingsUsd)}</span></div>`;
  }

  function renderHelpModal() {
    const modal = $("helpModal");
    if (!modal) return;
    if (!helpOpen) {
      modal.classList.add("hidden");
      modal.innerHTML = "";
      return;
    }
    modal.classList.remove("hidden");
    const boxHtml = helpTab === "tour"
      ? `
        <div class="guide-stage">
          <img src="/guide-full.png" alt="AgentPulse Annotated Screen" />
          <svg class="guide-svg-overlay" viewBox="0 0 1440 900" preserveAspectRatio="none">
            <defs>
              <marker id="arrG" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse"><path d="M 0 1 L 10 5 L 0 9 z" fill="#3FD47A"/></marker>
              <marker id="arrS" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse"><path d="M 0 1 L 10 5 L 0 9 z" fill="#64D2FF"/></marker>
            </defs>
            <!-- ① Brand & Discovery -->
            <rect x="12" y="6" width="726" height="48" rx="8" fill="none" stroke="#3FD47A" stroke-width="2.5" stroke-dasharray="6,4"/>
            <circle cx="752" cy="30" r="13" fill="#3FD47A"/><text x="752" y="35" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">1</text>
            <!-- ② Controls: Switch + ? + Compact -->
            <rect x="798" y="6" width="616" height="48" rx="8" fill="none" stroke="#64D2FF" stroke-width="2.5" stroke-dasharray="6,4"/>
            <circle cx="780" cy="30" r="13" fill="#64D2FF"/><text x="780" y="35" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">2</text>
            <!-- ③ 4 Parallel Quotas + Gemini Drawer -->
            <rect x="16" y="68" width="1394" height="204" rx="8" fill="none" stroke="#FFFFFF" stroke-width="2.5" stroke-dasharray="7,4"/>
            <circle cx="1392" cy="84" r="13" fill="#FFFFFF"/><text x="1392" y="89" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">3</text>
            <!-- ⑥ Tab Bar -->
            <rect x="16" y="278" width="955" height="48" rx="6" fill="none" stroke="#F2B33D" stroke-width="2.5" stroke-dasharray="5,4"/>
            <circle cx="992" cy="302" r="13" fill="#F2B33D"/><text x="992" y="307" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">6</text>
            <!-- ④ KPI Row & RAM/VRAM -->
            <rect x="16" y="338" width="1394" height="144" rx="8" fill="none" stroke="#3FD47A" stroke-width="2.5" stroke-dasharray="6,4"/>
            <circle cx="1392" cy="356" r="13" fill="#3FD47A"/><text x="1392" y="361" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">4</text>
            <!-- ⑤ Workspaces & 3-View Chart -->
            <rect x="16" y="491" width="1394" height="404" rx="8" fill="none" stroke="#64D2FF" stroke-width="2.5" stroke-dasharray="6,4"/>
            <line x1="678" y1="513" x2="646" y2="513" stroke="#64D2FF" stroke-width="2.5" marker-end="url(#arrS)"/>
            <line x1="710" y1="513" x2="738" y2="513" stroke="#64D2FF" stroke-width="2.5" marker-end="url(#arrS)"/>
            <circle cx="694" cy="513" r="13" fill="#64D2FF"/><text x="694" y="518" text-anchor="middle" font-size="14" font-weight="800" fill="#0A0A0A">5</text>
          </svg>
        </div>
        <div class="guide-legend-grid">
          <div class="guide-item"><span class="guide-num" style="background:#3FD47A">1</span><div><b>${esc(t("guide_1_title"))}</b><p>${esc(t("guide_1_desc"))}</p></div></div>
          <div class="guide-item"><span class="guide-num" style="background:#64D2FF">2</span><div><b>${esc(t("guide_2_title"))}</b><p>${esc(t("guide_2_desc"))}</p></div></div>
          <div class="guide-item"><span class="guide-num" style="background:#FFFFFF">3</span><div><b>${esc(t("guide_3_title"))}</b><p>${esc(t("guide_3_desc"))}</p></div></div>
          <div class="guide-item"><span class="guide-num" style="background:#3FD47A">4</span><div><b>${esc(t("guide_4_title"))}</b><p>${esc(t("guide_4_desc"))}</p></div></div>
          <div class="guide-item"><span class="guide-num" style="background:#64D2FF">5</span><div><b>${esc(t("guide_5_title"))}</b><p>${esc(t("guide_5_desc"))}</p></div></div>
          <div class="guide-item"><span class="guide-num" style="background:#F2B33D">6</span><div><b>${esc(t("guide_6_title"))}</b><p>${esc(t("guide_6_desc"))}</p></div></div>
        </div>`
      : `
        <div class="activation-grid">
          <div class="act-card"><b>Claude Code</b><p class="muted" style="margin:0">${esc(t("act_claude_desc"))}</p><code>~/.claude/projects &amp; ~/.claude/settings.json</code></div>
          <div class="act-card"><b>Codex</b><p class="muted" style="margin:0">${esc(t("act_codex_desc"))}</p><code>~/.codex/sessions/**/rollout-*.jsonl</code></div>
          <div class="act-card"><b>Antigravity + Gemini</b><p class="muted" style="margin:0">${esc(t("act_agy_desc"))}</p><code>~/.gemini/antigravity/brain &amp; ~/.gemini/tmp</code></div>
          <div class="act-card"><b>Grok (xAI)</b><p class="muted" style="margin:0">${esc(t("act_grok_desc"))}</p><code>~/.grok (GROK_HOME) / API Key</code></div>
          <div class="act-card"><b>Local AI (Ollama / LM Studio / llama.cpp)</b><p class="muted" style="margin:0">${esc(t("act_local_desc"))}</p><code>127.0.0.1:11434 · :1234 · :17421</code></div>
        </div>`;

    modal.innerHTML = `
      <div class="help-backdrop" id="helpBackdrop"></div>
      <div class="help-dialog">
        <div class="help-head">
          <h2 id="helpModalTitle">${esc(t("help_title"))}</h2>
          <div class="inline-actions">
            <div class="trend-tabs">
              <button type="button" class="trend-tab ${helpTab === "tour" ? "active" : ""}" id="btnHelpTabTour">${esc(t("help_tab_tour"))}</button>
              <button type="button" class="trend-tab ${helpTab === "activation" ? "active" : ""}" id="btnHelpTabAct">${esc(t("help_tab_activation"))}</button>
            </div>
            <button type="button" class="pill-btn" id="btnCloseHelp">${esc(t("help_close"))}</button>
          </div>
        </div>
        <div class="help-body">${boxHtml}</div>
      </div>`;

    $("helpBackdrop").onclick = () => { helpOpen = false; renderHelpModal(); };
    $("btnCloseHelp").onclick = () => { helpOpen = false; renderHelpModal(); };
    $("btnHelpTabTour").onclick = () => { helpTab = "tour"; renderHelpModal(); };
    $("btnHelpTabAct").onclick = () => { helpTab = "activation"; renderHelpModal(); };
  }

  function renderMainAndSubagents() {
    const all = snap.Sessions || [];
    const mains = all.filter((s) => s.Role !== "subagent");
    const subs = all.filter((s) => s.Role === "subagent");

    $("mainRosterStats").textContent = `${mains.length} (${mains.filter((s) => s.IsCurrentlyActive).length} active)`;
    $("subRosterStats").textContent = `${subs.length} (${subs.filter((s) => s.IsCurrentlyActive).length} active)`;

    const ttlRiskCount = subs.filter((s) => s.TtlSeverity === "red" || s.TtlSeverity === "expired").length;
    const subLoopCount = subs.filter((s) => s.LoopSeverity === "warn" || s.LoopSeverity === "critical").length;
    $("subKpiGrid").innerHTML = `
      <div class="kpi-card"><div class="kpi-label">${t("cmp_subagents")}</div><div class="kpi-value">${subs.length}</div><div class="kpi-sub">${subs.filter((s) => s.IsCurrentlyActive).length} active</div></div>
      <div class="kpi-card"><div class="kpi-label">5m TTL Alerts</div><div class="kpi-value" style="color:${ttlRiskCount > 0 ? "var(--amber)" : "var(--green)"}">${ttlRiskCount}</div><div class="kpi-sub">Subagent 5m TTL</div></div>
      <div class="kpi-card"><div class="kpi-label">${t("loop_warn")}</div><div class="kpi-value" style="color:${subLoopCount > 0 ? "var(--red)" : "var(--green)"}">${subLoopCount}</div><div class="kpi-sub">3x warn / 5x crit</div></div>`;

    $("mainFamilyHost").innerHTML = renderFamilyGroups(mains, false);
    $("subFamilyHost").innerHTML = renderFamilyGroups(subs, true);
    bindCardInteractions();
  }

  function familyOrderIndex(fam) {
    const idx = FAMILY_ORDER.indexOf(fam);
    return idx >= 0 ? idx : 99;
  }

  function familyTickClass(fam) {
    const f = (fam || "").toLowerCase();
    if (f === "claude") return "claude";
    if (f === "codex") return "codex";
    if (f === "gemma") return "gemma";
    if (f === "qwen") return "qwen";
    if (f === "antigravity") return "";
    return "local";
  }

  function renderFamilyGroups(list, isSubTab) {
    if (!list.length) {
      return `<div class="muted">${isSubTab ? "—" : t("cmp_no_active")}</div>`;
    }

    const byFamily = new Map();
    for (const s of list) {
      const fam = s.Family || "LocalLLM";
      if (!byFamily.has(fam)) byFamily.set(fam, []);
      byFamily.get(fam).push(s);
    }

    const sortedFamilies = [...byFamily.entries()].sort(([fa, listA], [fb, listB]) => {
      const aAct = listA.some((x) => x.IsCurrentlyActive) ? 0 : 1;
      const bAct = listB.some((x) => x.IsCurrentlyActive) ? 0 : 1;
      if (aAct !== bAct) return aAct - bAct;
      const ia = familyOrderIndex(fa), ib = familyOrderIndex(fb);
      if (ia !== ib) return ia - ib;
      return fa.localeCompare(fb);
    });

    return sortedFamilies.map(([fam, items]) => {
      const activeItems = items.filter((x) => x.IsCurrentlyActive).sort((a, b) => new Date(b.LastActivityUtc) - new Date(a.LastActivityUtc));
      const inactiveItems = items.filter((x) => !x.IsCurrentlyActive).sort((a, b) => new Date(b.LastActivityUtc) - new Date(a.LastActivityUtc));
      const isStandbyFam = activeItems.length === 0;
      const dynTag = items.some((x) => x.IsDynamicLocalFamily) ? ` <span class="badge b-idle">LOCAL</span>` : "";

      return `
        <section class="family-block ${isStandbyFam ? "standby-family" : ""}">
          <div class="family-header">
            <div class="family-title-wrap">
              <span class="family-tick ${familyTickClass(fam)}"></span>
              <h2 class="family-title">${esc(fam)}</h2>${dynTag}
            </div>
            <span class="family-count">${activeItems.length} active / ${items.length}</span>
          </div>
          ${activeItems.length > 0 ? `<div class="spotlight-grid">${activeItems.map((s) => renderSpotlightCard(s)).join("")}</div>` : ""}
          ${inactiveItems.length > 0 ? `<div class="inactive-rail">${inactiveItems.map((s) => renderRailRow(s)).join("")}</div>` : ""}
        </section>`;
    }).join("");
  }

  function renderCtxRow(sessionId, glyph, color, label, items) {
    const arr = items || [];
    if (arr.length === 0) {
      return `<div class="ctx-row"><div class="ctx-key"><span style="color:${color}">${glyph}</span> ${label}</div><div class="ctx-vals"><span class="muted">—</span></div></div>`;
    }
    const top3 = arr.slice(0, 3);
    const rest = arr.slice(3);
    const ctxKey = `${sessionId}|${label}`;
    const isOpen = expandedCtx.has(ctxKey);
    return `
      <div class="ctx-row">
        <div class="ctx-key"><span style="color:${color}">${glyph}</span> ${label} <span class="ctx-count">${arr.length}</span></div>
        <div class="ctx-vals">
          ${top3.map((x) => `<span class="ctx-chip" title="${esc(x)}">${esc(x)}</span>`).join("")}
          ${rest.length > 0 ? `<details class="ctx-more" data-ctx-key="${esc(ctxKey)}" ${isOpen ? "open" : ""}><summary>+${rest.length}</summary><div class="ctx-more-list">${rest.map((x) => `<span class="ctx-chip" title="${esc(x)}">${esc(x)}</span>`).join("")}</div></details>` : ""}
        </div>
      </div>`;
  }

  function renderStatusLedList(title, activeItems, installedPool) {
    const actSet = new Set((activeItems || []).map((x) => x.toLowerCase()));
    const merged = new Map();
    for (const a of (activeItems || [])) merged.set(a.toLowerCase(), { name: a, active: true, tag: "LIVE" });
    for (const inv of (installedPool || [])) {
      const k = inv.Name.toLowerCase();
      if (!merged.has(k)) merged.set(k, { name: inv.Name, active: inv.IsActiveNow || actSet.has(k), tag: inv.Ecosystem });
    }
    const sorted = [...merged.values()].sort((a, b) => (a.active === b.active ? a.name.localeCompare(b.name) : a.active ? -1 : 1));
    const activeCount = sorted.filter((x) => x.active).length;

    return `
      <div class="status-box">
        <h4>${esc(title)} <span class="ctx-count">${activeCount}/${sorted.length}</span></h4>
        ${sorted.length === 0
          ? `<div class="muted">—</div>`
          : `<ul class="status-rows">${sorted.slice(0, 8).map((r) => `
              <li class="${r.active ? "is-active" : "is-inactive"}">
                <i class="led ${r.active ? "on" : "off"}"></i>
                <span class="st-name" title="${esc(r.name)}">${esc(r.name)}</span>
                <span class="st-tag">${esc(r.tag)}</span>
              </li>`).join("")}</ul>`}
      </div>`;
  }

  function renderSpotlightCard(s) {
    const totIn = Math.max(1, s.TotalInputTokens);
    const rPct = (s.CacheReadTokens * 100 / totIn).toFixed(1);
    const otherPct = Math.max(0, 100 - parseFloat(rPct)).toFixed(1);
    const runState = s.RunState || "Active";
    const ledCls = runState === "Running" ? "on pulse-led" : runState === "Active" ? "sky" : runState === "Idle" ? "amber" : runState === "Standby" ? "purple" : "off";

    let ttlPill = "";
    if (s.TtlSeverity && s.TtlSeverity !== "none" && s.TtlRemainingSeconds != null) {
      const cls = s.TtlSeverity === "expired" || s.TtlSeverity === "red" ? "b-crit" : s.TtlSeverity === "amber" ? "b-warn" : "b-active";
      const lbl = s.TtlRemainingSeconds <= 0 ? "TTL EXPIRED" : `TTL ${Math.floor(s.TtlRemainingSeconds / 60)}:${String(Math.floor(s.TtlRemainingSeconds % 60)).padStart(2, "0")}`;
      ttlPill = `<span class="badge ${cls}" title="${esc(s.TtlAdvisory || "Prefill TTL")}">${lbl}</span>`;
    }

    const eco = s.AgentKind === "claude" ? "ClaudeCode" : s.AgentKind === "codex" ? "Codex" : "Antigravity";
    const skillPool = (snap.Inventory || []).filter((i) => i.Kind === "Skill" && (i.Ecosystem === eco || i.Ecosystem === "Workspace" || i.Ecosystem === "SharedAgents"));
    const pluginPool = (snap.Inventory || []).filter((i) => i.Kind === "Plugin" && (i.Ecosystem === eco || i.Ecosystem === "Antigravity"));

    const ctx = s.ExecutionContext || {};
    const ctxPct = s.ContextWindowLimit > 0 ? Math.min(100, s.LatestContextTokens * 100 / s.ContextWindowLimit) : 0;
    const isExpanded = expandedCoT.has(s.SessionId);
    const cotBody = snap.Settings?.PrivacyMask
      ? `<span class="muted">🔒 Privacy Mask ON (Ctrl+Shift+M)</span>`
      : s.LatestCoTPreview
        ? `<div class="cot-text">${esc(s.LatestCoTPreview)}</div>`
        : `<span class="muted">${esc(s.LatestCoTHint || "—")}</span>`;

    const cotBadge = s.LatestCoTVisibility === "RawStream"
      ? `<span class="badge b-raw">Raw CoT</span>`
      : s.LatestCoTVisibility === "Summary"
        ? `<span class="badge b-summary">Summary</span>`
        : s.LatestCoTVisibility === "EncryptedOrOmitted"
          ? `<span class="badge b-hidden">🔒 Hidden (${fmtTok(s.ReasoningTokens)})</span>`
          : `<span class="badge b-idle">CoT N/A</span>`;

    return `
      <article class="agent-card spotlight state-${esc(runState)} ${s.LoopSeverity === "critical" ? "loop-critical" : s.LoopSeverity === "warn" ? "loop-warn" : ""}">
        <div class="agent-top">
          <div>
            <h3 class="agent-name">${esc(s.DisplayName)}</h3>
            ${s.ParentDisplayName ? `<div class="parent-link">↳ ${esc(s.ParentDisplayName)}</div>` : ""}
          </div>
          <div class="inline-actions">
            ${ttlPill}
            ${s.LoopSeverity === "critical" ? `<span class="badge b-crit">🔥 LOOP ${s.ConsecutiveRepeatCount}×</span>` : s.LoopSeverity === "warn" ? `<span class="badge b-warn">⚠ LOOP ${s.ConsecutiveRepeatCount}×</span>` : ""}
            <span class="state-pill state-${esc(runState)}"><i class="led ${ledCls}"></i>${esc(runState)}</span>
          </div>
        </div>

        <dl class="group-values">
          <div><dt>Model</dt><dd title="${esc(s.Model)}">${esc(s.Model || "—")}</dd></div>
          <div><dt>Surface</dt><dd title="${esc(s.AppSurface)}">${esc(s.AppSurface || "—")}</dd></div>
          <div><dt>Project / Task</dt><dd title="${esc(s.ProjectOrTask)}">${esc(s.ProjectOrTask || "—")}</dd></div>
        </dl>

        <div class="exec-ctx">
          ${renderCtxRow(s.SessionId, "◆", "var(--amber)", t("ctx_cond"), ctx.Conditions)}
          ${renderCtxRow(s.SessionId, "▣", "var(--sky)", t("ctx_harn"), ctx.Harnesses)}
          ${renderCtxRow(s.SessionId, "❯", "var(--purple)", t("ctx_prompt"), ctx.Prompts)}
          ${renderCtxRow(s.SessionId, "⬡", "var(--green)", t("ctx_mod"), ctx.Modules)}
        </div>

        <div class="status-columns">
          ${renderStatusLedList("Skills", s.ActiveSkills, skillPool)}
          ${renderStatusLedList("Plugins", s.ActivePlugins, pluginPool)}
        </div>

        <div class="progress-row">
          <div class="progress-meta">
            <span>${t("cache_hit_label")} <b style="color:var(--sky)">${fmtPct(s.CacheHitRate)}</b> (Warm ${fmtPct(s.WarmCacheHitRate)})</span>
            <span>${t("net_saved")} ${fmtUsd(s.NetCacheSavingsUsd)}</span>
          </div>
          <div class="progress-track">
            <div class="seg-cache" style="width:${rPct}%"></div>
            <div class="seg-uncached" style="width:${otherPct}%"></div>
          </div>
        </div>

        <div class="progress-row">
          <div class="progress-meta">
            <span>Context Window</span>
            <span>${ctxPct.toFixed(0)}%</span>
          </div>
          <div class="progress-track"><div class="progress-fill" style="width:${ctxPct.toFixed(1)}%"></div></div>
        </div>

        <div class="cot-drawer">
          <div class="inline-actions" style="justify-content:space-between">
            ${cotBadge}
            <button class="pill-btn" style="padding:2px 8px;font-size:11px" data-toggle-cot="${esc(s.SessionId)}">${isExpanded ? "▲" : "CoT ▼"}</button>
          </div>
          ${isExpanded ? cotBody : ""}
        </div>
      </article>`;
  }

  function renderRailRow(s) {
    const runState = s.RunState || "Standby";
    const ledCls = runState === "Idle" ? "amber" : runState === "Standby" ? "purple" : "off";
    const isExpanded = expandedRail.has(s.SessionId);
    const skCount = (s.ActiveSkills || []).length;
    const modCount = ((s.ExecutionContext || {}).Modules || []).length;

    return `
      <div class="rail-row-wrap">
        <button class="rail-row" data-toggle-rail="${esc(s.SessionId)}">
          <i class="led ${ledCls}"></i>
          <span class="rail-name" title="${esc(s.DisplayName)}">${esc(s.DisplayName)}</span>
          <span class="rail-meta" title="${esc(s.Model)} · ${esc(s.AppSurface)} · ${esc(s.ProjectOrTask)}">${esc(s.Model)} · ${esc(s.AppSurface)} · ${esc(s.ProjectOrTask)}</span>
          <span class="rail-counts">M ${modCount} · S ${skCount} · ${esc(runState)}</span>
        </button>
        ${isExpanded ? `<div class="rail-detail">${renderSpotlightCard(s)}</div>` : ""}
      </div>`;
  }

  function bindCardInteractions() {
    document.querySelectorAll("[data-toggle-cot]").forEach((b) => {
      b.onclick = (e) => {
        e.stopPropagation();
        const id = b.dataset.toggleCot;
        if (expandedCoT.has(id)) expandedCoT.delete(id);
        else expandedCoT.add(id);
        renderMainAndSubagents();
      };
    });
    document.querySelectorAll("[data-toggle-rail]").forEach((b) => {
      b.onclick = () => {
        const id = b.dataset.toggleRail;
        if (expandedRail.has(id)) expandedRail.delete(id);
        else expandedRail.add(id);
        renderMainAndSubagents();
      };
    });
    document.querySelectorAll("[data-ctx-key]").forEach((det) => {
      det.ontoggle = () => {
        const k = det.dataset.ctxKey;
        if (det.open) expandedCtx.add(k);
        else expandedCtx.delete(k);
      };
    });
  }

  function renderCoTStream() {
    const entries = snap.CoTStream || [];
    const filterEl = $("cotAgentFilter");
    if (document.activeElement === filterEl) return;
    const feed = $("cotStreamList");
    const prevScroll = feed.scrollTop;
    const curVal = filterEl.value;
    const names = [...new Set(entries.map((e) => e.AgentName))];
    filterEl.innerHTML = `<option value="ALL">${t("all_agents")}</option>` + names.map((n) => `<option value="${esc(n)}">${esc(n)}</option>`).join("");
    if (names.includes(curVal)) filterEl.value = curVal;

    const visible = entries.filter((e) => filterEl.value === "ALL" || e.AgentName === filterEl.value);
    feed.innerHTML = visible.length === 0
      ? `<div class="muted">—</div>`
      : visible.map((e) => {
        const badge = e.Visibility === "RawStream"
          ? `<span class="badge b-raw">Raw CoT</span>`
          : e.Visibility === "Summary"
            ? `<span class="badge b-summary">Summary</span>`
            : `<span class="badge b-hidden">🔒 Hidden · ${fmtTok(e.ReasoningTokens)} tok</span>`;
        const body = snap.Settings?.PrivacyMask
          ? `<div class="muted">${t("mask_on")}</div>`
          : e.Text
            ? `<div class="cot-text">${esc(e.Text)}</div>`
            : `<div class="muted">${esc(e.Hint || "Encrypted / Omitted")}</div>`;
        return `
          <div class="cot-item">
            <div class="inline-actions" style="justify-content:space-between;margin-bottom:6px">
              <div><b>${esc(e.AgentName)}</b> · <span class="muted">${esc(e.Model)}</span></div>
              <div class="inline-actions">${badge}<span class="muted">${fmtClock(e.TimestampUtc, true)}</span></div>
            </div>
            ${body}
          </div>`;
      }).join("");
    feed.scrollTop = prevScroll;
  }

  function renderCacheTab() {
    const days = snap.DailyTrend || [];
    const isPayg = snap.Settings?.BillingMode === "ApiPayg";
    const costCol = isPayg ? t("cost_actual") : t("cost_eq");
    $("dailyTableWrap").innerHTML = `
      <table>
        <thead><tr><th>Date</th><th>Cache Read</th><th>Cache Write</th><th>Uncached</th><th>Output</th><th>Hit Rate</th><th>${esc(costCol)}</th><th>${esc(t("net_saved"))}</th></tr></thead>
        <tbody>${days.slice().reverse().map((d) => `
          <tr>
            <td>${d.Date}</td><td>${fmtTok(d.CacheRead)}</td><td>${fmtTok(d.CacheWrite)}</td>
            <td>${fmtTok(d.UncachedInput)}</td><td>${fmtTok(d.OutputTokens)}</td>
            <td style="color:var(--sky)"><b>${fmtPct(d.CacheHitRate)}</b></td><td>${fmtUsd(d.CostUsd)}</td><td style="color:var(--green)">${fmtUsd(d.NetSavingsUsd)}</td>
          </tr>`).join("")}
        </tbody>
      </table>`;

    const busts = snap.CacheBusts || [];
    $("cacheBustList").innerHTML = busts.length === 0
      ? `<div class="muted">—</div>`
      : busts.map((b) => `
        <div class="cot-item">
          <div class="inline-actions" style="justify-content:space-between">
            <span><span class="badge b-crit">${esc(b.Kind)}</span> <b>${esc(b.AgentName)}</b> (${esc(b.Model)})</span>
            <span class="muted">${fmtClock(b.TimestampUtc, true)} · ${fmtTok(b.RewrittenTokens)} tok (~${fmtUsd(b.EstimatedWasteUsd)})</span>
          </div>
          <div class="muted" style="margin-top:4px">${esc(b.Detail)} (${(b.PreviousHitRate * 100).toFixed(0)}% → ${(b.CurrentHitRate * 100).toFixed(0)}%)</div>
        </div>`).join("");
  }

  function renderLocalTab() {
    const hw = snap.SystemHardware || {};
    const gpus = snap.Gpus || [];
    const ramRow = hw.RamTotalMb > 0 ? `
      <div class="progress-row">
        <div class="progress-meta">
          <span><b>System RAM</b></span>
          <span>${(hw.RamUsedMb / 1024).toFixed(1)} / ${(hw.RamTotalMb / 1024).toFixed(1)} GB (${hw.RamUsedPercent}%)</span>
        </div>
        <div class="progress-track"><div class="progress-fill" style="width:${Math.min(100, hw.RamUsedPercent)}%"></div></div>
      </div>` : "";

    $("gpuSummaryList").innerHTML = ramRow + (gpus.length === 0
      ? `<div class="muted">—</div>`
      : gpus.map((g) => {
        const pct = g.TotalVramMb > 0 ? Math.min(100, g.UsedVramMb * 100 / g.TotalVramMb) : 0;
        return `
          <div class="progress-row">
            <div class="progress-meta">
              <span><b>${esc(g.Name)}</b> (${esc(g.Source)})</span>
              <span>${g.UsedVramMb.toFixed(0)} / ${g.TotalVramMb > 0 ? g.TotalVramMb.toFixed(0) : "?"} MB · ${g.UtilizationPercent ?? 0}% ${g.TemperatureC ? `· ${g.TemperatureC}°C` : ""}</span>
            </div>
            <div class="progress-track"><div class="progress-fill" style="width:${pct}%"></div></div>
          </div>`;
      }).join(""));

    const proxyOn = !!snap.Settings?.LocalTapProxyEnabled;
    const pPort = snap.Settings?.LocalTapProxyPort || 17421;
    $("btnToggleProxy").textContent = proxyOn ? `ON (:${pPort})` : "Proxy OFF";
    $("btnToggleProxy").classList.toggle("active", proxyOn);
    $("proxySnippets").textContent =
      `OLLAMA_HOST=http://127.0.0.1:${pPort}/ollama\n` +
      `OPENAI_BASE_URL=http://127.0.0.1:${pPort}/lmstudio/v1\n` +
      `# llama.cpp: http://127.0.0.1:${pPort}/llamacpp/v1`;

    const models = snap.LocalModels || [];
    $("localModelsList").innerHTML = models.length === 0
      ? `<div class="muted">—</div>`
      : `<table><thead><tr><th>Status</th><th>Family</th><th>Runtime</th><th>Model</th><th>Size</th><th>VRAM</th><th>Spill</th><th>GPU %</th></tr></thead><tbody>
        ${models.map((m) => `
          <tr>
            <td><span class="inline-actions"><i class="led ${m.IsLoaded ? "on" : "off"}"></i>${m.IsLoaded ? "Loaded" : "Standby"}</span></td>
            <td><b>${esc(m.Family)}</b></td>
            <td>${esc(m.Runtime)}</td><td><b>${esc(m.Name)}</b> ${m.Quantization ? `(${esc(m.Quantization)})` : ""}</td>
            <td>${fmtBytes(m.SizeBytes)}</td><td>${fmtBytes(m.VramBytes)}</td>
            <td style="color:${m.CpuSpillBytes > 0 ? "var(--amber)" : "var(--fg-2)"}">${fmtBytes(m.CpuSpillBytes)}</td>
            <td><b>${m.IsLoaded && m.SizeBytes > 0 ? m.GpuOffloadPercent.toFixed(1) + "%" : "—"}</b></td>
          </tr>`).join("")}
      </tbody></table>`;

    const procs = snap.Processes || [];
    $("processTableWrap").innerHTML = procs.length === 0
      ? `<div class="muted">—</div>`
      : `<table><thead><tr><th>Process</th><th>Type</th><th>PID</th><th>RAM (Working)</th><th>Dedicated VRAM</th><th>Shared GPU</th><th>GPU %</th><th>Ports</th></tr></thead><tbody>
        ${procs.map((p) => `
          <tr>
            <td><b>${esc(p.Name)}</b></td><td>${esc(p.Category)}</td>
            <td>${p.Pid} (+${p.ChildProcessCount})</td>
            <td>${p.RamWorkingSetMb.toFixed(0)} MB</td>
            <td><b>${p.DedicatedVramMb.toFixed(0)} MB</b></td>
            <td style="color:${p.SharedGpuMemoryMb > 128 ? "var(--amber)" : "var(--fg-2)"}">${p.SharedGpuMemoryMb.toFixed(0)} MB</td>
            <td>${p.GpuUtilizationPercent.toFixed(1)}%</td>
            <td>${(p.ListeningPorts || []).join(", ") || "—"}</td>
          </tr>`).join("")}
      </tbody></table>`;
  }

  function renderModules() {
    const q = ($("moduleFilterInput").value || "").toLowerCase();
    const allInv = (snap.Inventory || []).filter((i) =>
      !q || i.Name.toLowerCase().includes(q) || i.Ecosystem.toLowerCase().includes(q) || i.Kind.toLowerCase().includes(q));

    const active = allInv.filter((i) => i.IsActiveNow);
    const inactive = allInv.filter((i) => !i.IsActiveNow);

    $("inventorySummaryBar").innerHTML = `
      <span class="badge b-active"><i class="led on"></i>${t("active_now")} ${active.length}</span>
      <span class="badge b-idle"><i class="led off"></i>${t("inactive_standby")} ${inactive.length}</span>`;

    if (allInv.length === 0) {
      $("inventorySplitWrap").innerHTML = `<div class="muted">—</div>`;
      return;
    }

    const renderRows = (rows, isInactive) => rows.slice(0, 150).map((i) => {
      const pathStr = snap.Settings?.PrivacyMask ? i.SourcePath.replace(/[A-Za-z]:\\Users\\[^\\]+/i, "C:\\Users\\<user>") : i.SourcePath;
      return `
        <li class="${isInactive ? "is-inactive" : "is-active"}" style="grid-template-columns:10px 90px 110px 1.2fr 64px 1.6fr;padding:5px 8px">
          <i class="led ${i.IsActiveNow ? "on" : "off"}"></i>
          <span class="st-tag">${esc(i.Kind)}</span>
          <span class="st-tag">${esc(i.Ecosystem)}</span>
          <span class="st-name" title="${esc(i.Name)}">${esc(i.Name)}</span>
          <span class="st-tag">${i.InvocationCount}</span>
          <span class="st-tag" style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap" title="${esc(pathStr)}">${esc(pathStr)}</span>
        </li>`;
    }).join("");

    $("inventorySplitWrap").innerHTML = `
      ${active.length > 0 ? `<div class="status-box" style="margin-bottom:12px"><h4>${t("active_now")}</h4><ul class="status-rows">${renderRows(active, false)}</ul></div>` : ""}
      ${inactive.length > 0 ? `<div class="inactive-rail"><div class="status-box"><h4>${t("inactive_standby")}</h4><ul class="status-rows">${renderRows(inactive, true)}</ul></div></div>` : ""}`;
  }

  function renderKeysAndSettings(force = false) {
    if (!force && ($("tab-keys").contains(document.activeElement) || dirtyKeyInputs.size > 0)) return;

    const balances = snap.ApiBalances || [];
    $("apiBalanceGrid").innerHTML = balances.map((b) => {
      const pid = esc(b.Provider);
      return `
      <div class="balance-card">
        <div class="inline-actions" style="justify-content:space-between">
          <b>${esc(b.DisplayName)}</b>
          <span class="badge ${b.CapabilityTier === "DirectBalance" ? "b-active" : b.CapabilityTier === "AdminUsageOnly" ? "b-summary" : "b-idle"}">${esc(b.CapabilityTier)}</span>
        </div>
        <div class="muted">${esc(b.Note)}</div>
        <div>
          ${t("payg_balance")}: <b>${b.RemainingBalanceUsd != null ? fmtUsd(b.RemainingBalanceUsd) : "—"}</b>
          · ${t("payg_reported_spend")}: <b>${b.PeriodSpendUsd != null ? fmtUsd(b.PeriodSpendUsd) : "—"}</b>
          · ${t("payg_local_est")}: <span class="muted">${b.EstimatedLocalSpendUsd != null ? fmtUsd(b.EstimatedLocalSpendUsd) : "—"}</span>
        </div>
        <div class="muted">Key: ${b.HasConfiguredKey ? `<code>${esc(b.MaskedKey)}</code>` : "—"}</div>
        <div class="inline-actions">
          <input type="password" class="text-input" style="flex:1" placeholder="API Key (DPAPI)" id="key-${pid}" />
          <input type="number" step="0.01" class="text-input" style="width:92px" placeholder="Budget$" id="budget-${pid}" value="${b.ManualBudgetUsd ?? ""}" />
          <button class="pill-btn" data-save-key="${pid}">${t("save_btn")}</button>
          ${b.HasConfiguredKey ? `<button class="pill-btn" data-del-key="${pid}">${t("delete_btn")}</button>` : ""}
        </div>
      </div>`;
    }).join("");

    document.querySelectorAll("#tab-keys input, #tab-keys select").forEach((inp) => {
      inp.oninput = () => dirtyKeyInputs.add(inp.id);
    });
    document.querySelectorAll("[data-save-key]").forEach((btn) => {
      btn.onclick = async () => {
        const prov = btn.dataset.saveKey;
        const apiKey = $("key-" + prov).value;
        const bVal = $("budget-" + prov).value;
        await fetch("/api/keys", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            provider: prov,
            apiKey: apiKey || null,
            manualBudgetUsd: bVal !== "" ? parseFloat(bVal) : null
          })
        });
        dirtyKeyInputs.delete("key-" + prov);
        dirtyKeyInputs.delete("budget-" + prov);
        await fetchSnapshot();
        renderKeysAndSettings(true);
      };
    });
    document.querySelectorAll("[data-del-key]").forEach((btn) => {
      btn.onclick = async () => {
        await fetch("/api/keys/" + encodeURIComponent(btn.dataset.delKey), { method: "DELETE" });
        await fetchSnapshot();
        renderKeysAndSettings(true);
      };
    });

    const claudeCard = (snap.AgentQuotas || []).find((q) => q.AgentId === "claude");
    const hookStatusBtn = claudeCard?.HookConfigured
      ? `<button type="button" class="pill-btn warn" id="btnUninstallClaudeHook">Uninstall Claude statusLine Hook</button>`
      : `<button type="button" class="pill-btn active" id="btnInstallClaudeHook">${t("hook_connect_btn")}</button>`;

    $("hooksGuide").innerHTML = `
      <div class="inline-actions">${hookStatusBtn}</div>
      <div class="muted">Claude Code <code>~/.claude/settings.json</code> non-destructive <code>statusLine</code> (chaining any existing command safely):</div>
      <pre class="code-box">"statusLine": {
  "type": "command",
  "command": "\"AgentPulse.exe\" --statusline-forward"
}</pre>
      <div class="muted">Grok CLI logs auto-watched from <code>~/.grok</code>, <code>GROK_HOME</code>, or <code>~/.grok-cli</code>.</div>`;

    if ($("btnInstallClaudeHook")) {
      $("btnInstallClaudeHook").onclick = async () => {
        await fetch("/api/hooks/claude/install", { method: "POST" });
        await fetchSnapshot();
        renderKeysAndSettings(true);
      };
    }
    if ($("btnUninstallClaudeHook")) {
      $("btnUninstallClaudeHook").onclick = async () => {
        await fetch("/api/hooks/claude/install", { method: "DELETE" });
        await fetchSnapshot();
        renderKeysAndSettings(true);
      };
    }

    const s = snap.Settings || {};
    const plans = s.SubscriptionPlans || {};
    const caps = s.EstimatedCapsUsd || {};
    const optHtml = (opts, sel) => opts.map((o) => `<option value="${esc(o)}" ${o === sel ? "selected" : ""}>${esc(o)}</option>`).join("");

    $("settingsForm").innerHTML = `
      <div class="muted" style="font-weight:600">${t("sub_plans_heading")}</div>
      <div class="plan-grid">
        <div class="plan-cell"><label>Claude Code</label><select class="select-input" id="planClaude">${optHtml(["Auto", "Free", "Pro", "Max (5x)", "Max (20x)", "Team", "API"], plans.claude || "Auto")}</select></div>
        <div class="plan-cell"><label>Codex</label><select class="select-input" id="planCodex">${optHtml(["Auto", "Free", "Go", "Plus", "Pro", "Pro 100", "Pro 200", "Pro 500", "Team", "API"], plans.codex || "Auto")}</select></div>
        <div class="plan-cell"><label>Antigravity</label><select class="select-input" id="planAgy">${optHtml(["Auto", "Free", "Plus", "Pro", "Ultra (5x)", "Ultra (20x)", "API"], plans.antigravity || "Auto")}</select></div>
        <div class="plan-cell"><label>Grok</label><select class="select-input" id="planGrok">${optHtml(["Auto", "Free", "SuperGrok", "SuperGrok Heavy", "API"], plans.grok || "Auto")}</select></div>
        <div class="plan-cell"><label>Gemini CLI</label><select class="select-input" id="planGemini">${optHtml(["Auto", "Free", "Plus", "Pro", "Ultra", "API"], plans.gemini || "Auto")}</select></div>
      </div>
      <button class="pill-btn" id="btnApplyPlans" style="align-self:flex-start">${t("plan_apply")}</button>
      <div class="muted" style="font-weight:600;margin-top:4px">${t("est_caps_title")}</div>
      <div class="plan-grid">
        <div class="plan-cell"><label>Claude 5h $</label><input type="number" step="1" class="text-input" id="capClaude5h" placeholder="Auto" value="${caps["claude-5h"] ?? ""}" /></div>
        <div class="plan-cell"><label>Claude 7d $</label><input type="number" step="1" class="text-input" id="capClaude7d" placeholder="Auto" value="${caps["claude-7d"] ?? ""}" /></div>
        <div class="plan-cell"><label>Antigravity 5h $</label><input type="number" step="1" class="text-input" id="capAgy5h" placeholder="Auto" value="${caps["antigravity-5h"] ?? ""}" /></div>
        <div class="plan-cell"><label>Antigravity 7d $</label><input type="number" step="1" class="text-input" id="capAgy7d" placeholder="Auto" value="${caps["antigravity-7d"] ?? ""}" /></div>
        <div class="plan-cell"><label>Grok 5h $</label><input type="number" step="1" class="text-input" id="capGrok5h" placeholder="Auto" value="${caps["grok-5h"] ?? ""}" /></div>
        <div class="plan-cell"><label>Grok 7d $</label><input type="number" step="1" class="text-input" id="capGrok7d" placeholder="Auto" value="${caps["grok-7d"] ?? ""}" /></div>
      </div>
      <button class="pill-btn" id="btnApplyCaps" style="align-self:flex-start">${t("apply_caps_btn")}</button>
      <label class="inline-actions"><input type="checkbox" id="chkPersistCot" ${s.PersistCoTText ? "checked" : ""} /> Persist CoT on Disk (Default OFF · RAM only)</label>
      <label class="inline-actions"><input type="checkbox" id="chkRedact" ${s.RedactSecrets ? "checked" : ""} /> Secret Redaction (NonBacktracking)</label>`;

    $("btnApplyPlans").onclick = async () => {
      await updateSettings({
        SubscriptionPlans: {
          claude: $("planClaude").value,
          codex: $("planCodex").value,
          antigravity: $("planAgy").value,
          grok: $("planGrok").value,
          gemini: $("planGemini").value
        }
      });
      dirtyKeyInputs.clear();
    };
    $("btnApplyCaps").onclick = async () => {
      const numOrZero = (id) => { const v = parseFloat($(id).value); return Number.isFinite(v) && v > 0 ? v : 0; };
      await updateSettings({
        EstimatedCapsUsd: {
          "claude-5h": numOrZero("capClaude5h"),
          "claude-7d": numOrZero("capClaude7d"),
          "antigravity-5h": numOrZero("capAgy5h"),
          "antigravity-7d": numOrZero("capAgy7d"),
          "grok-5h": numOrZero("capGrok5h"),
          "grok-7d": numOrZero("capGrok7d")
        }
      });
      dirtyKeyInputs.clear();
    };
    $("chkPersistCot").onchange = (e) => updateSettings({ PersistCoTText: e.target.checked });
    $("chkRedact").onchange = (e) => updateSettings({ RedactSecrets: e.target.checked });
  }

  fetchSnapshot();
  if (params.get("nosse") !== "1") {
    const es = new EventSource("/api/stream");
    es.addEventListener("snapshot", (ev) => {
      $("sseStatusDot").classList.remove("offline");
      try {
        snap = JSON.parse(ev.data);
        renderAll();
      } catch { }
    });
    es.onerror = () => {
      $("sseStatusDot").classList.add("offline");
    };
  }
})();
