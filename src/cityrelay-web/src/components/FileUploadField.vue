<template>
  <div class="file-upload-field">
    <input
      ref="inputRef"
      type="file"
      :accept="accept"
      style="display: none"
      @change="onFileSelected"
    />
    <el-button size="small" :loading="uploading" @click="inputRef?.click()">
      {{ buttonText }}
    </el-button>
    <span v-if="fileName" class="file-name">{{ fileName }}</span>
    <span v-else-if="modelValue" class="file-name">文件 #{{ modelValue }}</span>
    <span v-else class="muted">未上传</span>
    <el-button v-if="modelValue" link type="danger" size="small" @click="clear">清除</el-button>
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue'
import { uploadFileApi } from '@/api'

/**
 * 文件上传字段：选择文件后立即上传，回传文件主键（fileId）。
 * 上传失败由统一拦截器提示。
 */
const props = withDefaults(
  defineProps<{
    modelValue: number | null
    category: number
    accept?: string
    buttonText?: string
  }>(),
  {
    accept: 'image/*,.pdf',
    buttonText: '上传文件'
  }
)

const emit = defineEmits<{
  (e: 'update:modelValue', value: number | null): void
}>()

const inputRef = ref<HTMLInputElement | null>(null)
const uploading = ref(false)
const fileName = ref('')

watch(
  () => props.modelValue,
  (value) => {
    if (value === null) {
      fileName.value = ''
    }
  }
)

async function onFileSelected(event: Event): Promise<void> {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) {
    return
  }
  uploading.value = true
  try {
    const metadata = await uploadFileApi(file, props.category)
    fileName.value = metadata.originalFileName
    emit('update:modelValue', metadata.id)
  } catch {
    // 已统一提示。
  } finally {
    uploading.value = false
  }
}

function clear(): void {
  fileName.value = ''
  emit('update:modelValue', null)
}
</script>

<style scoped>
.file-upload-field {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.file-name {
  font-size: 13px;
  color: var(--cr-text-secondary);
}
</style>
