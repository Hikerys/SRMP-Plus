package main

import (
	"errors"
	"strings"
	"syscall"
	"unsafe"
)

var messageBox = syscall.NewLazyDLL("user32.dll").NewProc("MessageBoxW")
var filePicker = syscall.NewLazyDLL("comdlg32.dll").NewProc("GetOpenFileNameW")

func ptr(text string) *uint16 { p, _ := syscall.UTF16PtrFromString(text); return p }

func box(text string, flags uintptr) uintptr {
	result, _, _ := messageBox.Call(0, uintptr(unsafe.Pointer(ptr(text))), uintptr(unsafe.Pointer(ptr("SRMP+ Setup"))), flags)
	return result
}
func confirm(message string) bool { return box(message, 0x24) == 6 }
func notify(message string, failed bool) {
	if failed {
		box(message, 0x10)
	} else {
		box(message, 0x40)
	}
}

// OPENFILENAMEW layout for the native Windows file dialog.
type openFileName struct {
	size                               uint32
	owner, instance                    uintptr
	filter, customFilter               *uint16
	maxCustomFilter, filterIndex       uint32
	file                               *uint16
	maxFile                            uint32
	fileTitle                          *uint16
	maxFileTitle                       uint32
	initialDir, title                  *uint16
	flags                              uint32
	fileOffset, fileExtension          uint16
	defExt                             *uint16
	data, hook, templateName, reserved uintptr
	reserved2, flagsEx                 uint32
}

func chooseGame() (string, error) {
	buf := make([]uint16, 32768)
	filter := append(syscall.StringToUTF16("Slime Rancher (SlimeRancher.exe)"), syscall.StringToUTF16("SlimeRancher.exe")...)
	filter = append(filter, 0)
	op := openFileName{file: &buf[0], maxFile: uint32(len(buf)), filter: &filter[0], filterIndex: 1,
		title: ptr("Choose SlimeRancher.exe"), flags: 0x1000 | 0x800 | 0x8 | 0x80000}
	op.size = uint32(unsafe.Sizeof(op))
	result, _, _ := filePicker.Call(uintptr(unsafe.Pointer(&op)))
	if result == 0 {
		code, _, _ := syscall.NewLazyDLL("comdlg32.dll").NewProc("CommDlgExtendedError").Call()
		if code != 0 {
			return "", errors.New("Could not open the file picker. Move setup next to SlimeRancher.exe and try again.")
		}
		return "", nil
	}
	return syscall.UTF16ToString(buf), nil
}

func gameRunning() bool {
	snap, err := syscall.CreateToolhelp32Snapshot(syscall.TH32CS_SNAPPROCESS, 0)
	if err != nil {
		return false
	}
	defer syscall.CloseHandle(snap)
	var entry syscall.ProcessEntry32
	entry.Size = uint32(unsafe.Sizeof(entry))
	for err = syscall.Process32First(snap, &entry); err == nil; err = syscall.Process32Next(snap, &entry) {
		if strings.EqualFold(syscall.UTF16ToString(entry.ExeFile[:]), "SlimeRancher.exe") {
			return true
		}
	}
	return false
}
