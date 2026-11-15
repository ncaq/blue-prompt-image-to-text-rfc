"""Locations of the documents and data files in the repository."""

from dataclasses import dataclass
from pathlib import Path

# A file that only exists at the repository root.
ROOT_MARKER = "00-attributes.md"


class RepositoryNotFoundError(Exception):
    def __init__(self, start: Path) -> None:
        super().__init__(f"{ROOT_MARKER} not found in {start} or any parent directory")
        self.start = start


def find_root(start: Path) -> Path:
    """Walk up from `start` to the directory that contains the attribute document."""
    start = start.resolve()
    for d in (start, *start.parents):
        if (d / ROOT_MARKER).is_file():
            return d
    raise RepositoryNotFoundError(start)


@dataclass(frozen=True)
class Paths:
    root: Path

    @property
    def attributes(self) -> Path:
        return self.root / ROOT_MARKER

    @property
    def data(self) -> Path:
        return self.root / "data"

    @property
    def raw(self) -> Path:
        """Primary sources saved as downloaded, before any parsing."""
        return self.data / "raw"

    def data_file(self, name: str) -> Path:
        return self.data / name

    def raw_file(self, name: str) -> Path:
        return self.raw / name
