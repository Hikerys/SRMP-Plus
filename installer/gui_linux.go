package main

import (
	"errors"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
)

func dialog(kind, message string) (string, error) {
	name := "zenity"
	var args []string
	if _, err := exec.LookPath("zenity"); err == nil {
		args = []string{"--title=SRMP+ Setup", "--no-markup"}
		if kind == "pick" {
			args = []string{"--file-selection", "--title=Choose SlimeRancher.exe", "--file-filter=SlimeRancher.exe"}
		} else {
			args = append(args, "--"+kind, "--width=460", "--text="+message)
		}
	} else if _, err := exec.LookPath("kdialog"); err == nil {
		name = "kdialog"
		if kind == "pick" {
			args = []string{"--getopenfilename", os.Getenv("HOME"), "SlimeRancher.exe"}
		} else {
			action := map[string]string{"info": "--msgbox", "question": "--yesno", "error": "--error"}[kind]
			args = []string{"--title", "SRMP+ Setup", action, message}
		}
	} else {
		exec.Command("notify-send", "SRMP+ Setup", "Install Zenity or KDialog from your software center and try again.").Run()
		return "", errors.New("Zenity or KDialog required")
	}
	data, err := exec.Command(name, args...).Output()
	return strings.TrimSuffix(string(data), "\n"), err
}

func chooseGame() (string, error) {
	path, err := dialog("pick", "")
	if exit, ok := err.(*exec.ExitError); ok && exit.ExitCode() == 1 {
		return "", nil
	}
	return path, err
}

func notify(message string, failed bool) {
	if failed {
		dialog("error", message)
	} else {
		dialog("info", message)
	}
}

func confirm(message string) bool { _, err := dialog("question", message); return err == nil }

func gameRunning() bool {
	paths, _ := filepath.Glob("/proc/[0-9]*/comm")
	for _, path := range paths {
		b, _ := os.ReadFile(path)
		if strings.HasPrefix(strings.ToLower(string(b)), "slimerancher.ex") {
			return true
		}
	}
	return false
}
