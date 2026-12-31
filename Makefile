## Usage: make <target> [OPTION=value ...]
##
## Targets:
##   help        show this list
##   build       build the solution
##   test        build and test the solution
##   publish     build the finished app for this system into build/
##   dist        make every release file that this system can build in dist/
##   dist-app    only the desktop app of dist
##   dist-cli    only the command line of dist
##   dist-native only the native library of dist
##   dist-data   only the fixer data of dist (downloads about 3 GB the first time)
##   dist-theme  only the default theme of dist
##   release     push the tag of the current version, after a question: GitHub then drafts the release
##   sign        sign and publish that draft, after a question
##   sign-data   replace only the fixer data of the published release, after a question
##   keys        create the two keys that sign updates
##   clean       remove what build, test, publish and dist made
##
## Options:
##   CONFIG=Debug        for build and test (default: Release)
##   COVERAGE=yes        for test: write a coverage report into build/coverage
##   RID=osx-x64         for publish, dist, dist-app, dist-cli and dist-native (default: this computer)
##   APP=cli             for publish: gui, cli or native (default: gui)
##   CLI=path            for dist and dist-data: a finished ZZMI-Hub, so that none is built
##   KEY=spare           for sign: main or spare (default: main)
##   KEYS=folder         for sign, sign-data and keys: folder of the private keys (default: ~/ZZMI-Hub-keys)

CONFIG := Release
COVERAGE :=
RID :=
APP := gui
CLI :=
KEY := main
KEYS :=

# GNU Make for Windows finds a shell only by its whole file name.
SHELL := $(if $(filter Windows_NT,$(OS)),bash.exe,bash)

quote = '$(subst ','\'',$(1))'

# zsh hands over KEYS=~/folder as it is.
KEY_FOLDER = $(if $(filter ~/%,$(KEYS)),$(subst ~/,$(HOME)/,$(KEYS)),$(KEYS))

BUILD_OPTIONS = -p:TreatWarningsAsErrors=true --configuration $(call quote,$(CONFIG))

.PHONY: help build test publish dist dist-app dist-cli dist-native dist-data dist-theme release sign sign-data keys clean

.NOTPARALLEL:

help:
	@sed -n -e 's/^## //p' -e 's/^##$$//p' Makefile

build:
	dotnet build ZZMI-Hub.slnx $(BUILD_OPTIONS)

test:
	dotnet test --solution ZZMI-Hub.slnx $(BUILD_OPTIONS) $(if $(filter yes,$(COVERAGE)),--coverlet) --results-directory build/coverage --timeout 15m

publish:
	bash scripts/publish.sh $(call quote,$(APP)) $(call quote,$(RID))

dist: dist-app dist-cli dist-native dist-data dist-theme

dist-app:
	bash scripts/dist_app.sh gui $(call quote,$(RID))

dist-cli:
	bash scripts/dist_app.sh cli $(call quote,$(RID))

dist-native:
	bash scripts/dist_app.sh native $(call quote,$(RID))

dist-data:
	bash scripts/dist_data.sh $(call quote,$(CLI))

dist-theme:
	bash scripts/dist_theme.sh

release:
	bash scripts/release.sh

sign:
	$(if $(filter "main" "spare","$(KEY)"),,$(error KEY is main or spare, not $(KEY)))
	bash scripts/sign_release.sh $(if $(filter spare,$(KEY)),--spare) $(if $(KEYS),--keys $(call quote,$(KEY_FOLDER)))

sign-data:
	bash scripts/sign_data.sh $(if $(KEYS),--keys $(call quote,$(KEY_FOLDER)))

keys:
	bash scripts/create_update_keys.sh $(if $(KEYS),$(call quote,$(KEY_FOLDER)))

clean:
	bash scripts/clean.sh
