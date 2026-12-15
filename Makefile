MSG ?= push code

.PHONY: pc
pc:
	git add -A
	git commit -m "$(MSG)"
	git push
