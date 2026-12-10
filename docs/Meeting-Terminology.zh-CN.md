# 通用中英会议词库（v0.10.0）

已内置 215 条通用会议词语，覆盖议程、时间安排、发言、讨论、决策、任务、进度、风险、协作、远程会议和会后跟进。无需导入、联网下载或额外设置；首次创建翻译会话时读取一次，之后在本地复用。

## 实际作用

词库向现有翻译模型提供相关的中英用词和语义说明，以改善会议术语的一致性。它不是完整离线翻译引擎，也不修改语音识别结果或替换原文。模型仍须依据完整上下文翻译，保存会议记录前仍需用户确认。

英文采用完整词边界、大小写及常见连字符归一化；中英文都优先匹配长短语。每句话最多附带 8 个不同词条，附加提示最多 1536 个 UTF-16 字符。没有匹配词条时，沿用原来的翻译提示。缺失或格式错误的词库回退基础翻译，不阻断会议。

例如 meeting minutes 表示会议纪要，单独 minutes 不强制译成纪要；have reservations 可能是有所保留，也可能表示有预订，说明明确要求按上下文判断。共识不自动改成一致同意，目标日期不自动改成截止日期，尚未决定不改成已批准。原文中的否定、金额、日期、人名和不确定性仍须保留。

## 质量与延迟边界

普通话一乙评定口语语音水平，雅思 8 分评定综合英语能力，两者都不能作为词库或机器翻译的认证。这次以自然、准确、忠实、语境明确为目标，经过词义审阅和合成例句检查；不声称达到上述考试等级。

本地匹配不增加网络请求，但附加提示也可能增加模型处理时间。不能保证降低总延迟；语音识别、网络、服务排队和译文生成仍影响速度。词库也无法保证修复口音、噪声、漏词或未收录表达。实际证据见 [验证记录](Terminology-Validation.md)。

## 维护与复现

唯一运行时来源：[MeetingTerminology.txt](../Assets/Resources/MeetingTerminology.txt)。六列以制表符分隔：中文、英文、语义说明、中文别名、英文别名、类别；别名用分号分隔。215 条为本项目原创整理，并经过助手独立审阅，未导入第三方商业词典；尚未经外部语言教师或译员认证。

Unity EditMode 中的 MeetingTerminologyTests 验证全部主词形、边界、长短语、数量限制和格式错误。设置 FP2_TERMINOLOGY_EVIDENCE 为 D: 下的输出 JSON 路径后，测试也可导出 16 个合成对照句和实际 gateway 提示。显式运行 `python Tools/validate_meeting_terminology.py CASES OUTPUT` 可通过已有本地 UMN 中继进行至多 32 次在线对照请求；需要现有授权服务访问，可能计费，不读取真实会议记录。参考译文用于说明语义，不是唯一标准答案。

参考：[普通话水平测试等级标准](https://www.moe.gov.cn/jyb_xxgk/gk_gbgg/moe_0/moe_9/moe_40/tnull_117.html)、[IELTS 评分说明](https://ielts.org/take-a-test/your-results/ielts-scoring-in-detail)、[术语表的作用](https://docs.cloud.google.com/translate/docs/advanced/glossary)、[延迟优化原则](https://developers.openai.com/api/docs/guides/latency-optimization)。后两项为设计参考，本项目仍使用原有 UMN gateway，并未改用 Google 翻译或新增 OpenAI 账户。

## 全部词条

英文是常用对应表达，句中可按语法和上下文调整；并非强制逐字替换。

| 类别 | 中文 | 英文 | 语义说明 |
|---|---|---|---|
| meeting | 会议议程 | meeting agenda | Planned topics and order. |
| meeting | 会议纪要 | meeting minutes | Written summary of a meeting, not a time unit. |
| meeting | 会议记录 | meeting notes | Written notes of discussion; not necessarily a verbatim transcript. |
| meeting | 逐字稿 | transcript | Verbatim written speech. |
| meeting | 会议主持人 | meeting chair | Person leading the meeting, not furniture. |
| meeting | 参会人员 | attendees | People attending the meeting. |
| meeting | 会议邀请 | meeting invitation | Invitation to attend. |
| meeting | 会议链接 | meeting link | Link used to join. |
| meeting | 会议室 | meeting room | Room for a meeting. |
| meeting | 例会 | regular meeting | Recurring meeting. |
| meeting | 临时会议 | ad hoc meeting | Meeting arranged as needed. |
| meeting | 全体会议 | meeting of all participants | Choose plenary for a formal assembly or all-hands for an organization-wide staff meeting. |
| meeting | 分组讨论 | breakout discussion | Discussion in smaller groups. |
| meeting | 启动会议 | kickoff meeting | Meeting to begin work. |
| meeting | 进度会议 | progress meeting | Meeting to review progress. |
| meeting | 协调会议 | coordination meeting | Meeting to coordinate work. |
| meeting | 一对一会议 | one-on-one meeting | Meeting between two people. |
| meeting | 会前准备 | meeting preparation | Preparation before a meeting. |
| meeting | 会议目标 | meeting objectives | Purpose or intended outcomes of the meeting. |
| meeting | 会议时长 | meeting duration | Length of the meeting. |
| schedule | 日程安排 | schedule | Planned timing; choose verb or noun by context. |
| schedule | 时间段 | time slot | Available or assigned block of time. |
| schedule | 时区 | time zone | Geographical time standard. |
| schedule | 当地时间 | local time | Time at the stated location. |
| schedule | 北京时间 | Beijing time | China standard time; do not convert an unstated date/time. |
| schedule | 中部时间 | Central Time | Preserve the stated geographical zone and standard or daylight form; never assume a region or convert times. |
| schedule | 开始时间 | start time | Time an event begins. |
| schedule | 结束时间 | end time | Time an event ends. |
| schedule | 改期 | reschedule | Change an event's scheduled time or date. |
| schedule | 推迟会议 | postpone the meeting | Move a meeting later. |
| schedule | 将会议提前 | move the meeting earlier | Reschedule a meeting to an earlier time or date. |
| schedule | 取消会议 | cancel the meeting | Cancel, not merely postpone. |
| schedule | 准时开始 | start on time | Begin at the scheduled time. |
| schedule | 准时结束 | finish on time | End at the scheduled time. |
| schedule | 稍作休息 | take a short break | Brief pause during the meeting. |
| schedule | 下次会议 | next meeting | The following meeting. |
| schedule | 会议延期 | meeting postponement | Delay of the meeting. |
| schedule | 时间冲突 | scheduling conflict | Overlapping commitments. |
| schedule | 可用时间 | available time | Time available for an activity. |
| schedule | 预留时间 | set aside time | Reserve time for a task or discussion. |
| speaking | 轮流发言 | take turns speaking | One participant speaks at a time. |
| speaking | 请继续 | please continue | Invite someone to continue speaking. |
| speaking | 请稍等 | please wait a moment | Ask for a brief pause. |
| speaking | 请再说一遍 | could you repeat that | Polite request to repeat speech. |
| speaking | 请说慢一点 | could you speak more slowly | Polite request for slower speech. |
| speaking | 请澄清 | please clarify | Request clarification without implying disagreement. |
| speaking | 补充说明 | provide additional information | Add information or explanation; add context only when adding background. |
| speaking | 打断一下 | sorry to interrupt | Polite interruption. |
| speaking | 确认一下 | just to confirm | Check understanding or details. |
| speaking | 我的理解是 | my understanding is | State an interpretation, not a confirmed fact. |
| speaking | 换句话说 | in other words | Restate an idea. |
| speaking | 举个例子 | for example | Introduce an example. |
| speaking | 具体来说 | specifically | Introduce detail. |
| speaking | 回到正题 | get back to the topic | Return to the discussion topic. |
| speaking | 下一位发言者 | next speaker | Person speaking next. |
| speaking | 发言时间 | speaking time | Time allocated for speaking. |
| speaking | 提问环节 | question-and-answer session | Time set aside for questions. |
| speaking | 开放讨论 | open discussion | Discussion open to participants. |
| speaking | 征求意见 | ask for feedback | Invite opinions or suggestions. |
| speaking | 有不同意见 | have a different view | Express disagreement respectfully. |
| discussion | 讨论要点 | discussion points | Main topics for discussion. |
| discussion | 核心问题 | key issue | Main matter to address. |
| discussion | 背景信息 | background information | Context for the discussion. |
| discussion | 相关信息 | relevant information | Information pertinent to the topic. |
| discussion | 初步想法 | initial idea | Tentative, not an agreed decision. |
| discussion | 建议方案 | proposed approach | Suggested approach, not yet approved. |
| discussion | 替代方案 | alternative option | Another possible approach. |
| discussion | 可行性 | feasibility | Whether an approach can be carried out. |
| discussion | 优先事项 | priorities | Items considered most important. |
| discussion | 优先级 | priority level | Relative order of importance. |
| discussion | 利弊 | pros and cons | Advantages and disadvantages. |
| discussion | 取舍 | trade-off | A compromise between competing benefits or costs; translate the verb weigh according to syntax. |
| discussion | 共同目标 | shared goal | Goal held by participants. |
| discussion | 分歧 | difference of opinion | Disagreement; preserve degree and tone. |
| discussion | 共识 | consensus | Shared agreement, not necessarily a formal vote. |
| discussion | 关键假设 | key assumption | Assumption rather than an established fact. |
| discussion | 待确认事项 | items to confirm | Unresolved items needing confirmation. |
| discussion | 进一步讨论 | further discussion | Discussion still needed. |
| discussion | 议题范围 | scope of discussion | Boundaries of the discussion. |
| discussion | 讨论结果 | discussion outcomes | Results of discussion; do not invent decisions. |
| decision | 决策依据 | basis for the decision | Reasons/evidence supporting a decision. |
| decision | 最终决定 | final decision | Decision explicitly described as final. |
| decision | 初步决定 | tentative decision | Provisional decision, not final. |
| decision | 达成一致 | reach agreement | Agree on an issue. |
| decision | 一致同意 | unanimous agreement | All participants agree; do not infer this from consensus alone. |
| decision | 多数人同意 | a majority agree | More than half agree; not unanimous. |
| decision | 有所保留 | have reservations | Use only for concerns or qualified disagreement; reservations for rooms, meals or travel means bookings. |
| decision | 暂缓决定 | defer the decision | Delay deciding without approving or rejecting. |
| decision | 重新考虑 | reconsider | Consider again, not automatically reverse. |
| decision | 表决 | vote | Formal decision by votes; choose noun/verb by context. |
| decision | 赞成票 | votes in favor | Votes supporting a proposal. |
| decision | 反对票 | votes against | Votes opposing a proposal. |
| decision | 弃权 | abstain | Decline to vote, not oppose. |
| decision | 批准方案 | approve the proposal | Explicit approval of the proposal. |
| decision | 否决方案 | reject the proposal | Explicit rejection of the proposal. |
| decision | 待批准 | pending approval | Not yet approved. |
| decision | 有条件批准 | conditional approval | Approval subject to conditions. |
| decision | 决策记录 | decision log | Record of decisions and rationale. |
| decision | 达成共识 | reach a consensus | Reach shared agreement. |
| decision | 没有定论 | no conclusion has been reached | No final conclusion, not agreement to proceed. |
| actions | 行动事项 | action item | Concrete follow-up task. |
| actions | 待办事项 | to-do item | Task still to do. |
| actions | 负责人 | person responsible | Person responsible or in charge of the task; do not impose a formal accountability distinction. |
| actions | 任务负责人 | task owner | Person responsible for a task. |
| actions | 责任分工 | division of responsibilities | Allocation of responsibilities. |
| actions | 分配任务 | assign tasks | Allocate work to people. |
| actions | 后续跟进 | follow-up | Subsequent action after discussion. |
| actions | 下一步行动 | next steps | Actions to take next. |
| actions | 完成标准 | completion criteria | Conditions for declaring work complete. |
| actions | 验收标准 | acceptance criteria | Conditions for accepting work. |
| actions | 交付成果 | deliverable | Output to be delivered. |
| actions | 任务清单 | task list | List of work items. |
| actions | 工作计划 | work plan | Plan for carrying out work. |
| actions | 落实方案 | implement the plan | Put the plan into practice. |
| actions | 实施计划 | implementation plan | A plan describing how work will be carried out; not the act of executing a plan. |
| actions | 协调资源 | coordinate resources | Organize resources across people or teams. |
| actions | 提供支持 | provide support | Offer assistance. |
| actions | 确认责任人 | confirm who is responsible | Identify or confirm the person responsible. |
| actions | 跟踪进展 | track progress | Monitor how work is progressing. |
| actions | 完成任务 | complete the task | Finish a task; preserve whether requested or achieved. |
| delivery | 截止日期 | deadline | Final due date, not a target estimate. |
| delivery | 目标日期 | target date | Planned date; not necessarily a firm deadline. |
| delivery | 预计完成时间 | estimated completion time | Estimate, not a commitment. |
| delivery | 时间表 | timeline | Planned sequence/timing of work. |
| delivery | 里程碑 | milestone | Significant planned achievement. |
| delivery | 按计划进行 | on schedule | Progress matching the plan. |
| delivery | 提前完成 | finish ahead of schedule | Complete earlier than planned. |
| delivery | 进度落后 | behind schedule | Progress later than planned. |
| delivery | 延期交付 | delayed delivery | Delivery later than planned. |
| delivery | 延长截止日期 | extend the deadline | Allow a later deadline. |
| delivery | 缩短周期 | reduce the time required | Reduce duration; use cycle or turnaround time when that is the stated meaning. |
| delivery | 工作进度 | work progress | Status of ongoing work. |
| delivery | 当前状态 | current status | Status at present. |
| delivery | 已完成 | completed | Finished; preserve negation and tense in the sentence. |
| delivery | 进行中 | in progress | Started but not yet finished. |
| delivery | 尚未开始 | not started | Work has not begun. |
| delivery | 暂停执行 | put on hold | Temporarily pause work; not permanently cancel. |
| delivery | 剩余工作 | remaining work | Work still to be done. |
| delivery | 预计延误 | expected delay | Predicted delay, not necessarily confirmed. |
| delivery | 更新进度 | provide a progress update | Report current progress. |
| risk | 风险评估 | risk assessment | Evaluation of potential problems. |
| risk | 潜在风险 | potential risk | Possible, not certain, problem. |
| risk | 风险缓解措施 | risk mitigation measures | Actions to reduce risk. |
| risk | 应急方案 | contingency plan | Plan if an adverse event occurs. |
| risk | 备选方案 | backup plan | Alternative if the main plan fails. |
| risk | 阻碍因素 | obstacle | An impediment to progress; use blocker only if it prevents progress. |
| risk | 依赖关系 | dependency | Work/resource prerequisite. |
| risk | 资源限制 | resource constraints | Limits on available resources. |
| risk | 预算限制 | budget constraints | Limits on spending. |
| risk | 时间限制 | time constraints | Limits on available time. |
| risk | 工作量 | workload | Amount of work. |
| risk | 成本估算 | cost estimate | Estimated cost, not confirmed spending. |
| risk | 预算调整 | budget adjustment | Change to planned spending. |
| risk | 影响范围 | scope of impact | Extent of an issue's effects. |
| risk | 紧急程度 | urgency | How quickly action is needed. |
| risk | 待解决问题 | unresolved issue | Problem that still needs resolution. |
| risk | 解决方案 | solution | Proposed or actual solution as indicated by context. |
| risk | 根本原因 | root cause | Underlying cause of a problem. |
| risk | 升级处理 | escalate the issue | Refer an issue to a higher decision level. |
| risk | 需要协助 | need assistance | Request help. |
| collaboration | 跨团队协作 | cross-team collaboration | Cooperation between teams. |
| collaboration | 利益相关方 | stakeholder | Person or group affected by the work. |
| collaboration | 反馈意见 | feedback | Comments or evaluation, not automatic agreement. |
| collaboration | 建设性意见 | constructive feedback | Feedback intended to improve work. |
| collaboration | 信息同步 | share updates | Keep people informed, not database synchronization. |
| collaboration | 共同确认 | confirm jointly | Verify with the other participants. |
| collaboration | 明确职责 | clarify responsibilities | Make responsibility allocation clear. |
| collaboration | 保持沟通 | stay in touch | Maintain communication. |
| collaboration | 沟通渠道 | communication channel | Means of communication. |
| collaboration | 联系人 | contact person | Person to contact. |
| collaboration | 共享文档 | shared document | Document accessible to collaborators. |
| collaboration | 最新版本 | latest version | Most recent version. |
| collaboration | 修订版本 | revised version | Version with changes. |
| collaboration | 修改意见 | suggested edits | Suggested changes to a document. |
| collaboration | 审阅文档 | review the document | Examine a document. |
| collaboration | 批准发布 | approve for release | Authorize publication/release. |
| collaboration | 保密信息 | confidential information | Information requiring confidentiality. |
| collaboration | 访问权限 | access permissions | Permission to access a resource. |
| collaboration | 后续邮件 | follow-up email | Email sent after an earlier discussion. |
| collaboration | 书面确认 | written confirmation | Confirmation in writing. |
| remote | 屏幕共享 | screen sharing | Showing a screen to participants. |
| remote | 静音麦克风 | mute the microphone | Turn off audio input. |
| remote | 取消静音 | unmute | Enable audio input. |
| remote | 音频回声 | audio echo | Repeated or reflected sound in the audio. |
| remote | 背景噪声 | background noise | Unwanted sound behind speech. |
| remote | 网络延迟 | network latency | Delay in network communication. |
| remote | 连接中断 | connection lost | Network connection interrupted. |
| remote | 重新连接 | reconnect | Restore a connection. |
| remote | 听不清楚 | cannot hear clearly | Poor intelligibility or volume, not necessarily no sound. |
| remote | 声音断断续续 | the audio is breaking up | Intermittent audio. |
| remote | 画面卡住 | the video is frozen | Video stops updating. |
| remote | 打开摄像头 | turn on the camera | Enable video. |
| remote | 关闭摄像头 | turn off the camera | Disable video. |
| remote | 录制会议 | record the meeting | Capture meeting audio/video as stated. |
| remote | 实时字幕 | live captions | Captions displayed during speech/discussion. |
| wrapup | 总结要点 | summarize the key points | Summarize stated points without inventing content. |
| wrapup | 确认行动事项 | confirm the action items | Review follow-up tasks. |
| wrapup | 回顾决定 | recap the decisions | Review decisions already made. |
| wrapup | 尚未解决 | still unresolved | Not yet resolved. |
| wrapup | 留待下次讨论 | discuss at the next meeting | Defer discussion, not resolve the issue. |
| wrapup | 会后跟进 | follow up after the meeting | Continue action after the meeting. |
| wrapup | 发送会议纪要 | send the meeting minutes | Distribute the written meeting summary. |
| wrapup | 分享会议记录 | share the meeting notes | Distribute the notes of the meeting. |
| wrapup | 结束会议 | close the meeting | Bring a meeting to an end. |
| wrapup | 感谢参与 | thank you for participating | Thank participants. |
| wrapup | 还有其他问题吗 | are there any other questions | Invite remaining questions. |
| wrapup | 确认下一步 | confirm the next steps | Check what happens next. |
| wrapup | 定期跟进 | follow up regularly | Follow up at regular intervals. |
| wrapup | 经验总结 | lessons learned | Lessons from experience, not invented conclusions. |
| wrapup | 改进建议 | suggestions for improvement | Suggested improvements. |
| decision | 尚未作出决定 | no decision has been made | No decision yet; do not imply approval. |
| collaboration | 跨职能协作 | cross-functional collaboration | Collaboration across different functions or disciplines. |
| discussion | 权衡 | weigh the options | Compare competing benefits and costs; adapt the verb to its object. |
| speaking | 请讲 | please go ahead | Invite someone to start speaking; not necessarily to continue. |
| delivery | 预计完成日期 | estimated completion date | Estimated date, not a commitment. |
