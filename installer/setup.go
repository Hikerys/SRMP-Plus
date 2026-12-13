// The installer never loads code from a downloaded archive. It copies a fixed
// set of hash-checked files into a Slime Rancher directory chosen by the user.
package main

import (
	"archive/zip"
	"bytes"
	"crypto/sha256"
	_ "embed"
	"errors"
	"fmt"
	"io"
	"net/http"
	"os"
	"path/filepath"
	"strings"
	"time"
)

//go:embed SRMP.dll
var mod []byte

// The packager sets these from the tested build receipt.
var version, modHash string

const (
	managed    = "SlimeRancher_Data/Managed/"
	core       = managed + "UnityEngine.CoreModule.dll"
	animation  = "SRMP/srmultiplayer.dat"
	modPath    = "Mods/SRMP.dll"
	bundleSize = 59771
	maxArchive = 2 << 20
)

type dependency struct{ name, hash string }

var dependencies = []dependency{
	{managed + "0Harmony.dll", "954b29ea2aed5f853cd929773bc8783dffd4d10f056fbf7d945aa6703e544475"},
	{managed + "Newtonsoft.Json.dll", "f4fd69c5758cdf429b029186bd4763f1e0a61d55b5a86c4802702b6f89d9cf5e"},
	{managed + "System.Runtime.Serialization.dll", "8edfc3e256a50e8a000ee8a969dabf2c4b3f5f898132023ff7e07f27fd08e006"},
	{managed + "UnityCoreMod.dll", "4581c6d4d099d3a50329421531f41fc75677bc75b59605fae2eb1debd0bdfaff"},
	{core, "b96c6b3abb61914670fd49c8d45ea71b4bfe9b24607d61e6a408805d6d6cf224"},
	{animation, "2c1286d4712acec15e7ab2dd0aa89f27d8299589866c3d3bd677855be619e08f"},
}

// Both upstream archives contain byte-identical copies of the six dependencies.
var sources = []dependency{
	{"https://github.com/ZervoZadachin/srmp-public/releases/download/1525/SRMP_1525_WithAchievements_Standalone.zip", "3549a66f815065400c9799f849a10e4a1e803ac19c17f577e334fe4dafd1bec1"},
	{"https://github.com/SkyyWasTaken/srmp-public/releases/download/v1525/SRMP_1525_Standalone.zip", "01f4420e977299db07ce9b0182f69bbd97aae999ed3e36b00b8941a9ad47225f"},
}

func digest(b []byte) string { return fmt.Sprintf("%x", sha256.Sum256(b)) }

func download(url string) ([]byte, error) {
	client := http.Client{Timeout: 35 * time.Second, CheckRedirect: func(req *http.Request, via []*http.Request) error {
		if len(via) > 5 || req.URL.Scheme != "https" {
			return errors.New("unexpected download redirect")
		}
		return nil
	}}
	response, err := client.Get(url)
	if err != nil {
		return nil, err
	}
	defer response.Body.Close()
	if response.StatusCode != http.StatusOK {
		return nil, errors.New(response.Status)
	}
	return io.ReadAll(io.LimitReader(response.Body, maxArchive+1))
}

func fetch(read func(string) ([]byte, error)) ([]byte, error) {
	for _, source := range sources {
		b, err := read(source.name)
		if err == nil && len(b) <= maxArchive && digest(b) == source.hash {
			return b, nil
		}
	}
	return nil, errors.New("Could not download and verify the loader. Check your internet connection and access to GitHub, then try again.")
}

func extract(data []byte, required []dependency) (map[string][]byte, error) {
	archive, err := zip.NewReader(bytes.NewReader(data), int64(len(data)))
	if err != nil {
		return nil, err
	}
	result := map[string][]byte{}
	for _, dep := range required {
		name := dep.name
		if name == animation {
			name = modPath
		}
		var entry *zip.File
		for _, item := range archive.File {
			if item.Name != name {
				continue
			}
			if entry != nil || item.UncompressedSize64 > 4<<20 {
				return nil, fmt.Errorf("unexpected entry for %s", name)
			}
			entry = item
		}
		if entry == nil {
			return nil, fmt.Errorf("missing dependency %s", name)
		}
		f, err := entry.Open()
		if err != nil {
			return nil, err
		}
		b, err := io.ReadAll(io.LimitReader(f, (4<<20)+1))
		f.Close()
		if err != nil {
			return nil, err
		}
		if dep.name == animation {
			i := bytes.LastIndex(b, []byte("UnityFS\x00"))
			if i < 0 || len(b)-i < bundleSize {
				return nil, errors.New("missing animation bundle")
			}
			b = b[i : i+bundleSize]
		}
		if digest(b) != dep.hash {
			return nil, fmt.Errorf("verification failed for %s", dep.name)
		}
		result[dep.name] = b
	}
	return result, nil
}

func existing(root *os.Root, name string) ([]byte, error) {
	info, err := root.Lstat(name)
	if errors.Is(err, os.ErrNotExist) {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}
	if !info.Mode().IsRegular() || info.Size() > 48<<20 {
		return nil, fmt.Errorf("unexpected file at %s", name)
	}
	return root.ReadFile(name)
}

func verifyGame(root *os.Root) error {
	for _, n := range []string{"SlimeRancher.exe", managed + "Assembly-CSharp.dll", core} {
		file, err := root.Stat(n)
		if err != nil || !file.Mode().IsRegular() {
			return errors.New("Select SlimeRancher.exe in the first game's Windows installation. In Steam, open Manage → Browse local files.")
		}
	}
	return nil
}

func writeVerified(root *os.Root, name string, b []byte) error {
	if err := root.MkdirAll(filepath.Dir(name), 0755); err != nil {
		return err
	}
	if err := root.WriteFile(name, b, 0644); err != nil {
		return err
	}
	copy, err := root.ReadFile(name)
	if err != nil {
		return err
	}
	if !bytes.Equal(copy, b) {
		return fmt.Errorf("write verification failed for %s", name)
	}
	return nil
}

type change struct {
	name          string
	before, after []byte
}

// Prepare every file and a complete backup before replacing anything.
// If a replacement fails, restore just the files already changed.
func apply(root *os.Root, plan []change, rename func(string, string) error) (string, error) {
	if len(plan) == 0 {
		return "", nil
	}
	backup := "SRMP-Backups/Setup-" + time.Now().Format("20060102-150405.000000000")
	if err := root.MkdirAll("SRMP-Backups", 0755); err != nil {
		return "", err
	}
	if err := root.Mkdir(backup, 0755); err != nil {
		return "", err
	}
	staging := backup + "/staged"
	defer root.RemoveAll(staging)
	var added []string
	for _, c := range plan {
		if c.before != nil {
			if err := writeVerified(root, backup+"/original/"+c.name, c.before); err != nil {
				return "", err
			}
		} else {
			added = append(added, c.name)
		}
		if err := writeVerified(root, staging+"/"+c.name, c.after); err != nil {
			return "", err
		}
		if err := root.MkdirAll(filepath.Dir(c.name), 0755); err != nil {
			return "", err
		}
	}
	if err := writeVerified(root, backup+"/added.txt", []byte(strings.Join(added, "\n")+"\n")); err != nil {
		return "", err
	}
	for i, c := range plan {
		current, err := existing(root, c.name)
		if err == nil && ((current == nil) != (c.before == nil) || !bytes.Equal(current, c.before)) {
			err = fmt.Errorf("%s changed during setup", c.name)
		}
		if err == nil {
			err = rename(staging+"/"+c.name, c.name)
		}
		if err == nil {
			continue
		}
		for j := i - 1; j >= 0; j-- {
			previous := plan[j]
			var undo error
			if previous.before == nil {
				undo = root.Remove(previous.name)
			} else {
				undo = writeVerified(root, previous.name, previous.before)
			}
			if undo != nil {
				err = errors.Join(err, undo)
			}
		}
		return backup, fmt.Errorf("Installation interrupted. Check the backup in %s.\n%w", backup, err)
	}
	return backup, nil
}

func install(root *os.Root, payload []byte, expected string, get func() ([]byte, error)) (string, error) {
	if err := verifyGame(root); err != nil {
		return "", err
	}
	if len(payload) == 0 || digest(payload) != expected {
		return "", errors.New("Damaged installer. Download the release again.")
	}
	var missing []dependency
	original := map[string][]byte{}
	for _, dep := range dependencies {
		b, err := existing(root, dep.name)
		if err != nil {
			return "", err
		}
		if b == nil || digest(b) != dep.hash {
			missing = append(missing, dep)
			original[dep.name] = b
		}
	}
	old, err := existing(root, modPath)
	if err != nil {
		return "", err
	}
	var plan []change
	if len(missing) > 0 {
		data, err := get()
		if err != nil {
			return "", err
		}
		files, err := extract(data, missing)
		if err != nil {
			return "", err
		}
		for _, dep := range missing {
			plan = append(plan, change{dep.name, original[dep.name], files[dep.name]})
		}
	}
	if !bytes.Equal(old, payload) {
		plan = append(plan, change{modPath, old, payload})
	}
	return apply(root, plan, root.Rename)
}

func run() error {
	exe, err := os.Executable()
	if err != nil {
		return err
	}
	dir := filepath.Dir(exe)
	if _, err := os.Stat(filepath.Join(dir, "SlimeRancher.exe")); err != nil {
		path, err := chooseGame()
		if err != nil || path == "" {
			return err
		}
		if !strings.EqualFold(filepath.Base(path), "SlimeRancher.exe") {
			return errors.New("Please select SlimeRancher.exe.")
		}
		dir = filepath.Dir(path)
	}
	root, err := os.OpenRoot(dir)
	if err != nil {
		return err
	}
	defer root.Close()
	if err := verifyGame(root); err != nil {
		return err
	}
	if !confirm("Install SRMP+ " + version + " in this folder?\n\n" + dir + "\n\nClose Slime Rancher first. Setup downloads missing loader and animation files from GitHub and backs up files it replaces. Save games and profiles are preserved.") {
		return nil
	}
	if gameRunning() {
		return errors.New("Close Slime Rancher before installing.")
	}
	backup, err := install(root, mod, modHash, func() ([]byte, error) { return fetch(download) })
	if err != nil {
		return err
	}
	msg := "SRMP+ " + version + " is ready. Start the game and look for SRMP+ in the main menu."
	if backup != "" {
		msg += "\n\nBackup in " + filepath.Join(dir, backup)
	}
	notify(msg, false)
	return nil
}

func main() {
	if err := run(); err != nil {
		notify(err.Error(), true)
	}
}
