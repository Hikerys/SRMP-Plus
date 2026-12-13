package main

import (
	"archive/zip"
	"bytes"
	"errors"
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func game(t *testing.T) *os.Root {
	t.Helper()
	root, err := os.OpenRoot(t.TempDir())
	if err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() { root.Close() })
	for _, path := range []string{"SlimeRancher.exe", managed + "Assembly-CSharp.dll", core, "SRMP/userdata.json", "SRMP/ranch.player"} {
		if err := writeVerified(root, path, []byte("original")); err != nil {
			t.Fatal(err)
		}
	}
	return root
}

func checkData(t *testing.T, r *os.Root, path, expected string) {
	t.Helper()
	b, err := r.ReadFile(path)
	if err != nil || string(b) != expected {
		t.Fatalf("incorrect contents of %s: %v", path, err)
	}
}

func fixture(t *testing.T) []byte {
	t.Helper()
	last := dependencies
	t.Cleanup(func() { dependencies = last })
	bundle := append([]byte("UnityFS\x00"), bytes.Repeat([]byte{1}, bundleSize-8)...)
	dependencies = []dependency{{core, digest([]byte("loader"))}, {animation, digest(bundle)}}
	var buf bytes.Buffer
	archive := zip.NewWriter(&buf)
	files := map[string][]byte{
		core: []byte("loader"), modPath: append([]byte("old"), bundle...),
		"SRMP/userdata.json": []byte("unrelated"), "Mods/other.dll": []byte("unwanted"),
	}
	for name, data := range files {
		f, err := archive.Create(name)
		if err != nil {
			t.Fatal(err)
		}
		if _, err = f.Write(data); err != nil {
			t.Fatal(err)
		}
	}
	if err := archive.Close(); err != nil {
		t.Fatal(err)
	}
	return buf.Bytes()
}

func TestFirstInstallAndUpdate(t *testing.T) {
	r := game(t)
	archive := fixture(t)
	payload := []byte("test mod")
	backup, err := install(r, payload, digest(payload), func() ([]byte, error) { return archive, nil })
	if err != nil || backup == "" {
		t.Fatal(backup, err)
	}
	checkData(t, r, backup+"/original/"+core, "original")
	checkData(t, r, core, "loader")
	checkData(t, r, modPath, "test mod")
	checkData(t, r, "SRMP/userdata.json", "original")
	checkData(t, r, "SRMP/ranch.player", "original")
	if _, err := r.Stat("Mods/other.dll"); !errors.Is(err, os.ErrNotExist) {
		t.Fatal("unexpected file extracted")
	}
	offline := func() ([]byte, error) { t.Fatal("unexpected network access"); return nil, nil }
	if path, err := install(r, payload, digest(payload), offline); path != "" || err != nil {
		t.Fatal(path, err)
	}
	backup, err = install(r, mod, digest(mod), offline)
	if err != nil {
		t.Fatal(err)
	}
	checkData(t, r, backup+"/original/"+modPath, "test mod")
	checkData(t, r, modPath, string(mod))
}

func TestFailureLeavesGameIntact(t *testing.T) {
	r := game(t)
	archive := fixture(t)
	dependencies[1].hash = "invalid"
	for _, input := range [][]byte{nil, archive} {
		_, err := install(r, mod, digest(mod), func() ([]byte, error) { return input, nil })
		if err == nil {
			t.Fatal("accepted invalid download")
		}
	}
	_, err := install(r, mod, "damaged", func() ([]byte, error) { t.Fatal("downloaded before checking payload"); return nil, nil })
	if err == nil {
		t.Fatal("accepted invalid payload")
	}
	checkData(t, r, core, "original")
	if _, err := r.Stat(modPath); !errors.Is(err, os.ErrNotExist) {
		t.Fatal("installed an invalid file")
	}
}

func TestRollback(t *testing.T) {
	r := game(t)
	plan := []change{{core, []byte("original"), []byte("updated")}, {animation, nil, []byte("added")}, {modPath, nil, mod}}
	backup, err := apply(r, plan, func(from, to string) error {
		if to == modPath {
			return errors.New("file in use")
		}
		return r.Rename(from, to)
	})
	if err == nil || !strings.Contains(err.Error(), "file in use") {
		t.Fatal(err)
	}
	checkData(t, r, core, "original")
	checkData(t, r, filepath.Join(backup, "original", core), "original")
	if _, err := r.Stat(animation); !errors.Is(err, os.ErrNotExist) {
		t.Fatal("incomplete rollback")
	}
}

func TestDownloadVerification(t *testing.T) {
	old := sources
	t.Cleanup(func() { sources = old })
	sources = []dependency{{"first", "wrong"}, {"second", digest([]byte("expected"))}}
	if _, err := fetch(func(url string) ([]byte, error) { return []byte("wrong"), nil }); err == nil {
		t.Fatal("accepted damaged archive")
	}
	b, err := fetch(func(url string) ([]byte, error) { return []byte("expected"), nil })
	if err != nil || string(b) != "expected" {
		t.Fatal(err)
	}
}

func TestWrongDirectory(t *testing.T) {
	root, err := os.OpenRoot(t.TempDir())
	if err != nil {
		t.Fatal(err)
	}
	defer root.Close()
	if verifyGame(root) == nil {
		t.Fatal("accepted a non-game directory")
	}
}
