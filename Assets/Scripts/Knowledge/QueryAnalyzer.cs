using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.Knowledge
{
    public static class QueryAnalyzer
    {
        public static List<KnowledgeId> GuessRequestedKnowledge(string playerText)
        {
            //デバック用ログ
            UnityEngine.Debug.Log($"[QueryAnalyzer] Analyzing player text: {playerText}");
            // 空チェックと小文字化
            var t = (playerText ?? "").ToLowerInvariant();
            var result = new List<KnowledgeId>();

            // 例：主人の名前
            if (t.Contains("主人") && (t.Contains("名前") || t.Contains("なまえ"))){
                result.Add(KnowledgeId.MasterName);
                //デバック用ログ
                UnityEngine.Debug.Log("[QueryAnalyzer] Matched MasterName");
            }

            if (t.Contains("主人") && (t.Contains("どんな") || t.Contains("人物") || t.Contains("プロフィール")))
                result.Add(KnowledgeId.MasterProfile);

            if (t.Contains("モヨリ") || t.Contains("モヨリソフト"))
                result.Add(KnowledgeId.CompanyMoyoriSoft);

            if (t.Contains("barth") || t.Contains("バース"))
                result.Add(KnowledgeId.BarthCorp);

            if (t.Contains("tomoni") || t.Contains("トモニ"))
                result.Add(KnowledgeId.TomoniApp);

            if (t.Contains("ここ") || t.Contains("取り調べ") || t.Contains("取調室"))
                result.Add(KnowledgeId.SceneInterrogationRoom);
            
            if (t.Contains("被害者") || t.Contains("殺された人") || t.Contains("犠牲者"))
                result.Add(KnowledgeId.VictimName);

            if (t.Contains("ルール") || t.Contains("規則") || t.Contains("アンドロイドの法律"))
                result.Add(KnowledgeId.RuleOfAndroid);

            if (t.Contains("君") || t.Contains("あなた") || t.Contains("シグレ"))
            {
                if (t.Contains("型番") || t.Contains("モデル"))
                    result.Add(KnowledgeId.MyProductionModel);
                
                if (t.Contains("名前") || t.Contains("なまえ"))
                    result.Add(KnowledgeId.MyProductionName);
                
                if (t.Contains("任務") || t.Contains("仕事") || t.Contains("ミッション") || t.Contains("役割"))
                    result.Add(KnowledgeId.MyMaineTask);
            }

            if (t.Contains("事件当日"))
            {
                if (t.Contains("何") || t.Contains("どんな")){
                    if (t.Contains("仕事") || t.Contains("作業") || t.Contains("タスク") || t.Contains("課題") )
                    {
                        result.Add(KnowledgeId.Xday_MyWork);
                    }
                }
            }
            return result;
        }
    }
}
