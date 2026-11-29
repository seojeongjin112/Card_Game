namespace Core
{
    // 게임에서 내는 효과음의 이름. 실제 파일과 음량은 SoundLibrary 에셋이 정한다.
    public enum SoundId
    {
        UiHover,
        UiClick,
        UiTab,
        UiOpen,
        UiConfirm,
        UiError,
        UiNotify,
        UiWhoosh,
        UiCoin,
        UiPowerOn,
        UiScoreTick,
        UiTickMatch,
        UiTickTimer,
        ResultWin,
        ResultLose,
        GradeRevealEpic,
        GradeRevealLegend,
        GradeChargeEpic,
        GradeChargeLegend,
        GradeCutInEpic,
        GradeCutInLegend,
        GradeGetEpic,
        GradeGetLegend,
        MatchFound,
        BattleHpDanger,
        BattleRoundStart,
        BattleBanner,
        BattleShieldBreak,
        BattleShieldGain,
        BattleClash,
        BattleCrit,
        HitNormal,
        HitHeavy,
        HitDevastating,
        Heal,
        CardFlip,
        CardDeal,
        CardSelect,
        CardDeselect,
        CardRerollMark,
        CardRerollRun,
        EffectActive,
        EffectPassive
    }

    // 배경음악의 이름. 전투 음악은 HP 차이에 따라 평소·우세·열세·접전으로 바뀐다.
    public enum MusicId
    {
        None,
        Lobby,
        BattleNormal,
        BattleWinning,
        BattleLosing,
        BattleClose,
        ResultWin,
        ResultLose
    }
}
