#!/usr/bin/env python3
"""튜토리얼 시작 확인 창(피그마 tutorial 프레임, node 917:29)의 상자 스프라이트를 굽는다.

  python3 Tools/make_tutorial_prompt_sprites.py

출력: Assets/Resources/UI/TutorialPrompt/*.png (+ 없으면 .meta 생성). 2배 해상도 — TutorialPromptUI 참고.
창 바탕·글상자·닫기 X는 설정 패널 스프라이트(Resources/UI/SettingsPanel)를 그대로 쓴다.
재생 아이콘(icon_play.png, icon_skip.png)은 피그마에서 내려받은 SVG를 3배로 래스터화한 원본이라 여기서 만들지 않는다.
"""
import os
import make_settings_panel_sprites as base

base.OUT = os.path.join(base.ROOT, "Assets", "Resources", "UI", "TutorialPrompt")


def main():
    # 닫기 상자 125 + 흰 바깥 띠 9 (970:315/970:316) — 고정 크기라 슬라이스 없음
    base.box("close_box", (143, 143, 20), [("ffffff", 9), ("000000", 10), ("e9c4f9", None)], (0, 0, 0, 0))
    # 버튼: 높이 103 알약, 테두리 7 (917:160 시작 / 917:167 건너뛰기) — 좌우만 슬라이스
    base.box("button_start", (110, 103, 51.5), [("6d0044", 7), ("ffceec", None)], (52, 0, 52, 0))
    base.box("button_skip", (110, 103, 51.5), [("6d0044", 7), ("d1ceff", None)], (52, 0, 52, 0))


if __name__ == "__main__":
    main()
