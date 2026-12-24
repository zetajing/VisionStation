"""人员身份识别接口预留。

第一版不加载 InsightFace，也不采集任何人脸特征。C# 侧 PersonResult 已保留
personId / personName / identityStatus / faceSimilarity 字段，后续只需实现本接口。
"""
from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Optional


@dataclass
class IdentityResult:
    person_id: Optional[str] = None
    person_name: Optional[str] = None
    identity_status: str = "Disabled"
    face_similarity: Optional[float] = None


class IdentityProvider:
    """身份识别提供器接口。返回值直接填入每帧 persons 的 identity 字段。"""

    name = "disabled"
    enabled = False

    def identify(self, frame: Any, detection: Any) -> IdentityResult:
        return IdentityResult()


class DisabledIdentityProvider(IdentityProvider):
    """第一版使用的空实现：始终返回 Disabled，不接触人脸数据。"""


class InsightFaceIdentityProvider(IdentityProvider):
    """后续接入 InsightFace 的占位类。第一版故意不加载人脸模型。"""

    name = "insightface"
    enabled = False

    def __init__(self, *args: Any, **kwargs: Any) -> None:
        raise NotImplementedError("第一版不启用人脸识别；请先完成授权、特征库与接口评审。")

    def identify(self, frame: Any, detection: Any) -> IdentityResult:
        raise NotImplementedError


def create_identity_provider(enabled: bool) -> IdentityProvider:
    if enabled:
        raise ValueError("第一版不启用人脸识别，identityEnabled 必须为 false。")
    return DisabledIdentityProvider()

