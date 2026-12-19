using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaHudGraphic;
using static PopAndProfit.SodaUI;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private sealed class TaskCard
        {
            internal MilestoneDefinition Task;
            internal RectTransform Root, Bar;
            internal TMP_Text Count, Status;
        }

        private const float TASK_VIEW_HEIGHT = 282f;
        private readonly List<TaskCard> taskCards = new();
        private readonly Button[] filters = new Button[3];
        private readonly TMP_Text[] chapterLabels = new TMP_Text[ObjectiveTracker.Chapters.Length];
        private RectTransform taskList, unlockCard, taskScrollMarker;
        private ScrollRect taskScroll;
        private TMP_Text taskHeading, taskHint, taskCount, taskEmpty, unlockText, currentReward;
        private ObjectiveTracker objectiveTracker;
        private int taskFilter;

        private void CreateProgressPage()
        {
            objectiveTracker = FindAnyObjectByType<ObjectiveTracker>();
            var page = pages[3];
            var objective = Surface(page,"Поточна ціль",0,185,894,98,Card);
            Left(objective,"ПОТОЧНА ЦІЛЬ",-249,28,350,11,Amber);
            taskHeading = Left(objective,"",-122,2,604,17,Color.white);
            taskHint = Left(objective,"",-20,-25,808,13,Muted,38);
            currentReward = Label(objective,"",326,10,196,54,14,Mint,TextAlignmentOptions.Right);
            for (int i = 0; i < chapterLabels.Length; i++)
            {
                var chapter = Surface(page, ObjectiveTracker.Chapters[i], -360 + 180 * i, 111, 174, 34, Card);
                chapterLabels[i] = Label(chapter, ObjectiveTracker.Chapters[i], 0, 0, 162, 30, 12, Muted);
            }
            taskCount = Left(page,"",-244,70,360,15,Muted);
            string[] names = {"Усі","Активні","Виконані"};
            for (int i=0;i<filters.Length;i++)
            {
                int filter = i;
                filters[i] = Action(page,names[i],152+100*i,70,94,34,() =>
                {
                    taskFilter = filter;
                    RefreshProgressPage();
                    taskScroll.verticalNormalizedPosition = 1;
                });
            }

            var view = Surface(page,"Список завдань",0,-96,900,TASK_VIEW_HEIGHT,Base);
            view.GetComponent<SodaHudGraphic>().raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            taskScroll = view.gameObject.AddComponent<ScrollRect>();
            taskList = Surface(view,"Завдання",0,0,894,TASK_VIEW_HEIGHT,Base);
            taskList.anchorMin = taskList.anchorMax = taskList.pivot = new Vector2(.5f,1);
            taskList.anchoredPosition = Vector2.zero;
            taskScroll.content = taskList;
            taskScroll.horizontal = false;
            taskScroll.movementType = ScrollRect.MovementType.Clamped;
            taskScroll.scrollSensitivity = 38;

            var rail = Surface(page,"Прокрутка",452,-96,4,TASK_VIEW_HEIGHT,Soft,2);
            taskScrollMarker = Surface(rail,"Позиція",0,0,4,100,Amber,2);
            taskScroll.onValueChanged.AddListener(_=>PositionTaskMarker());

            foreach (var task in milestones.Milestones)
            {
                if (task == null) continue;
                var card = Surface(taskList,task.Name,0,-57,894,110,Card);
                card.anchorMin = card.anchorMax = new Vector2(.5f,1);
                Left(card,task.Name,-118,32,610,17,Color.white);
                string chapter = ObjectiveTracker.Chapters[ObjectiveTracker.ChapterOf(task)];
                Left(card,chapter + " · " + task.Description,-34,7,778,14,Muted);
                var status = Label(card,"",309,33,232,28,14,Amber,TextAlignmentOptions.Right);
                var count = Label(card,"",307,-16,236,22,14,Color.white,TextAlignmentOptions.Right);
                Left(card,"Прогрес",-332,-16,182,12,Muted);
                taskCards.Add(new TaskCard { Task=task,Root=card,Bar=ProgressBar(card,0,-36,846),Count=count,Status=status });
            }
            unlockCard = Surface(taskList,"Доступ до обладнання",0,-85,894,168,Card);
            unlockCard.anchorMin = unlockCard.anchorMax = new Vector2(.5f,1);
            Left(unlockCard,"Доступ до обладнання",0,59,846,17,Color.white);
            unlockText = Left(unlockCard,"",0,-12,846,14,Muted,116);
            taskEmpty = Left(page,"Виконаних завдань ще немає.",0,22,846,16,Muted);
        }

        private void PositionTaskMarker()
        {
            float height = TASK_VIEW_HEIGHT * TASK_VIEW_HEIGHT / taskList.sizeDelta.y;
            taskScrollMarker.parent.gameObject.SetActive(height < TASK_VIEW_HEIGHT - 1f);
            taskScrollMarker.sizeDelta = new Vector2(4,height);
            taskScrollMarker.anchoredPosition = new Vector2(0,(Mathf.Clamp01(taskScroll.verticalNormalizedPosition)-.5f)*(TASK_VIEW_HEIGHT-height));
        }

        private void RefreshProgressPage()
        {
            if (objectiveTracker != null)
            {
                objectiveTracker.Refresh();
                taskHeading.text = objectiveTracker.Title;
                taskHint.text = objectiveTracker.Detail;
                for (int i = 0; i < chapterLabels.Length; i++)
                {
                    chapterLabels[i].color = i == objectiveTracker.Chapter ? Amber : Muted;
                }
                var active = objectiveTracker.ActiveMilestone;
                currentReward.text = objectiveTracker.ProgressLabel + (active == null ? "" : "\n+"+Money.Format(active.Reward));
            }
            int complete = 0, visible = 0;
            foreach (var row in taskCards)
            {
                var task = row.Task;
                bool done = task.IsCompleted;
                if (done) complete++;
                bool show = taskFilter == 0 || (taskFilter == 1 ? !done : done);
                row.Root.gameObject.SetActive(show);
                if (!show) continue;
                decimal progress = done ? task.Target : System.Math.Min(task.Target,milestones.GetProgress(task));
                bool active = objectiveTracker != null && objectiveTracker.ActiveMilestone == task;
                row.Root.anchoredPosition = new Vector2(0,-57-visible++*119);
                row.Status.text = done ? "✓ Виконано · +"+Money.Format(task.Reward) :
                    (active ? "Поточне" : progress > 0 ? "У процесі" : "Очікує прогресу") + " · +" + Money.Format(task.Reward);
                row.Status.color = done ? Mint : Amber;
                row.Count.text = $"{progress:0} / {task.Target}";
                FillProgress(row.Bar,task.Target > 0 ? (float)(progress/task.Target) : 0,done);
            }
            unlockCard.gameObject.SetActive(taskFilter == 0);
            if (taskFilter == 0)
            {
                var lines = new List<string>();
                foreach (var def in shop.Definitions)
                    lines.Add(def.DisplayName+" · "+(shop.IsUnlocked(def) ? "✓ Відкрито" : "Закрито · "+shop.GetUnlockDescription(def)));
                unlockText.text = string.Join("\n",lines);
                unlockCard.anchoredPosition = new Vector2(0,-84-visible*119);
            }
            taskList.sizeDelta = new Vector2(894,Mathf.Max(TASK_VIEW_HEIGHT,visible*119+(taskFilter==0?168:0)));
            PositionTaskMarker();
            taskCount.text = $"{complete} / {taskCards.Count} виконано";
            taskEmpty.gameObject.SetActive(visible == 0 && taskFilter != 0);
            taskEmpty.text = taskFilter == 2 ? "Виконаних завдань ще немає." : "Активних завдань немає.";
            for (int i=0;i<filters.Length;i++) Paint(filters[i],taskFilter==i ? Amber : Soft);
        }
    }
}
