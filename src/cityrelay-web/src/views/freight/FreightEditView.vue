<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else>
      <div class="page-card">
        <div class="page-header">
          <h3>{{ isEdit ? '修改货源' : '发布货源' }}</h3>
          <el-space>
            <el-button @click="router.back()">返回</el-button>
            <el-button type="primary" :loading="saving" @click="handleSubmit">
              {{ isEdit ? '保存修改' : '保存草稿' }}
            </el-button>
          </el-space>
        </div>

        <el-alert
          type="info"
          :closable="false"
          style="margin-bottom: 16px"
          title="新建货源为草稿状态；保存后由发布人本人在货源列表或详情中自行上架，上架后进入招募中。修改影响报价条件的字段会递增货源版本并使旧报价失效。"
        />

        <el-form label-width="120px" @submit.prevent>
          <h4 class="section-title">基本信息</h4>
          <el-row :gutter="16">
            <el-col :span="12">
              <el-form-item label="货源标题" required>
                <el-input v-model="form.freightTitle" maxlength="100" clearable placeholder="如 上海至杭州 普货整车" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="货物名称" required>
                <el-input v-model="form.cargoName" maxlength="100" clearable placeholder="如 日用百货" />
              </el-form-item>
            </el-col>
          </el-row>
          <el-row :gutter="16">
            <el-col :span="12">
              <el-form-item label="货物类型">
                <el-input v-model="form.cargoType" maxlength="50" clearable placeholder="选填，如 普货 / 冷链 / 大件设备" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="货物描述">
                <el-input v-model="form.cargoDescription" type="textarea" :rows="2" maxlength="500" placeholder="选填" />
              </el-form-item>
            </el-col>
          </el-row>

          <h4 class="section-title">货物量（数值与单位需成对填写）</h4>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="重量">
                <div class="pair-field">
                  <el-input-number v-model="form.weight" :min="0" :precision="3" :step="0.1" style="flex: 1" />
                  <el-select v-model="form.weightUnit" placeholder="单位" clearable style="width: 110px">
                    <el-option v-for="item in WeightUnitOptions" :key="item.value" :label="item.label" :value="item.value" />
                  </el-select>
                </div>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="体积">
                <div class="pair-field">
                  <el-input-number v-model="form.volume" :min="0" :precision="3" :step="0.1" style="flex: 1" />
                  <el-select v-model="form.volumeUnit" placeholder="单位" clearable style="width: 110px">
                    <el-option v-for="item in VolumeUnitOptions" :key="item.value" :label="item.label" :value="item.value" />
                  </el-select>
                </div>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="数量">
                <div class="pair-field">
                  <el-input-number v-model="form.quantity" :min="0" :precision="3" :step="1" style="flex: 1" />
                  <el-select v-model="form.quantityUnit" placeholder="单位" clearable style="width: 110px">
                    <el-option v-for="item in QuantityUnitOptions" :key="item.value" :label="item.label" :value="item.value" />
                  </el-select>
                </div>
              </el-form-item>
            </el-col>
          </el-row>

          <h4 class="section-title">起终点</h4>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="起点省编码" required>
                <el-select
                  v-model="form.originProvinceCode"
                  filterable
                  placeholder="请选择起点省份"
                  style="width: 100%"
                  @change="onOriginProvinceChange"
                >
                  <el-option
                    v-for="item in ProvinceOptions"
                    :key="item.code"
                    :label="`${item.name}（${item.code}）`"
                    :value="item.code"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="起点市编码" required>
                <el-select
                  v-model="form.originCityCode"
                  filterable
                  :disabled="!form.originProvinceCode"
                  :placeholder="form.originProvinceCode ? '请选择起点城市' : '请先选择起点省份'"
                  style="width: 100%"
                >
                  <el-option
                    v-for="item in originCityOptions"
                    :key="item.code"
                    :label="`${item.name}（${item.code}）`"
                    :value="item.code"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="起点区编码">
                <el-input v-model="form.originDistrictCode" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
          </el-row>
          <el-form-item label="起点详细地址">
            <el-input v-model="form.originAddress" maxlength="255" placeholder="选填，敏感信息按权限返回" clearable />
          </el-form-item>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="终点省编码" required>
                <el-select
                  v-model="form.destinationProvinceCode"
                  filterable
                  placeholder="请选择终点省份"
                  style="width: 100%"
                  @change="onDestinationProvinceChange"
                >
                  <el-option
                    v-for="item in ProvinceOptions"
                    :key="item.code"
                    :label="`${item.name}（${item.code}）`"
                    :value="item.code"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="终点市编码" required>
                <el-select
                  v-model="form.destinationCityCode"
                  filterable
                  :disabled="!form.destinationProvinceCode"
                  :placeholder="form.destinationProvinceCode ? '请选择终点城市' : '请先选择终点省份'"
                  style="width: 100%"
                >
                  <el-option
                    v-for="item in destinationCityOptions"
                    :key="item.code"
                    :label="`${item.name}（${item.code}）`"
                    :value="item.code"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="终点区编码">
                <el-input v-model="form.destinationDistrictCode" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
          </el-row>
          <el-form-item label="终点详细地址">
            <el-input v-model="form.destinationAddress" maxlength="255" placeholder="选填，敏感信息按权限返回" clearable />
          </el-form-item>

          <h4 class="section-title">装卸联系</h4>
          <el-row :gutter="16">
            <el-col :span="12">
              <el-form-item label="装货联系人">
                <el-input v-model="form.loadingContactName" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="装货联系电话">
                <el-input v-model="form.loadingContactPhone" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
          </el-row>
          <el-row :gutter="16">
            <el-col :span="12">
              <el-form-item label="卸货联系人">
                <el-input v-model="form.unloadingContactName" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="卸货联系电话">
                <el-input v-model="form.unloadingContactPhone" placeholder="选填" clearable />
              </el-form-item>
            </el-col>
          </el-row>

          <h4 class="section-title">装货时间</h4>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="装货时间类型" required>
                <el-select v-model="form.loadingTimeType" style="width: 100%" @change="onLoadingTimeTypeChange">
                  <el-option
                    v-for="(label, value) in FreightLoadingTimeTypeLabels"
                    :key="value"
                    :label="label"
                    :value="Number(value)"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <template v-if="form.loadingTimeType === FreightLoadingTimeType.SpecifiedRange">
              <el-col :span="8">
                <el-form-item label="装货开始时间" required>
                  <el-date-picker
                    v-model="form.loadingStartAt"
                    type="datetime"
                    value-format="YYYY-MM-DDTHH:mm:ss"
                    placeholder="选择开始时间"
                    style="width: 100%"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="装货结束时间" required>
                  <el-date-picker
                    v-model="form.loadingEndAt"
                    type="datetime"
                    value-format="YYYY-MM-DDTHH:mm:ss"
                    placeholder="选择结束时间"
                    style="width: 100%"
                  />
                </el-form-item>
              </el-col>
            </template>
          </el-row>

          <h4 class="section-title">车辆要求（选填）</h4>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="车型要求">
                <el-select v-model="form.requiredVehicleType" placeholder="不限" clearable style="width: 100%">
                  <el-option
                    v-for="(label, value) in VehicleTypeLabels"
                    :key="value"
                    :label="label"
                    :value="Number(value)"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="车长要求(米)">
                <el-input-number v-model="form.requiredVehicleLength" :min="0" :precision="2" :step="0.1" style="width: 100%" />
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="载重要求(吨)">
                <el-input-number v-model="form.requiredLoadWeight" :min="0" :precision="2" :step="0.1" style="width: 100%" />
              </el-form-item>
            </el-col>
          </el-row>

          <h4 class="section-title">定价与可见性</h4>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="定价模式" required>
                <el-select v-model="form.pricingType" style="width: 100%" @change="onPricingTypeChange">
                  <el-option
                    v-for="(label, value) in FreightPricingTypeLabels"
                    :key="value"
                    :label="label"
                    :value="Number(value)"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="预期价格">
                <el-input-number
                  v-model="form.expectedPrice"
                  :min="0"
                  :precision="2"
                  :step="10"
                  :disabled="form.pricingType === FreightPricingType.DriverQuotation"
                  style="width: 100%"
                />
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="币种">
                <el-input v-model="form.currencyCode" maxlength="10" placeholder="CNY" clearable />
              </el-form-item>
            </el-col>
          </el-row>
          <el-row :gutter="16">
            <el-col :span="8">
              <el-form-item label="可见性" required>
                <el-select v-model="form.visibilityType" style="width: 100%">
                  <el-option
                    v-for="(label, value) in FreightVisibilityTypeLabels"
                    :key="value"
                    :label="label"
                    :value="Number(value)"
                  />
                </el-select>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="过期时间">
                <el-date-picker
                  v-model="form.expiresAt"
                  type="datetime"
                  value-format="YYYY-MM-DDTHH:mm:ss"
                  placeholder="选填"
                  style="width: 100%"
                />
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { createFreightApi, getFreightApi, updateFreightApi } from '@/api'
import { CityOptionsByProvince, ProvinceOptions } from '@/data/regions'
import {
  FreightLoadingTimeType,
  FreightLoadingTimeTypeLabels,
  FreightPricingType,
  FreightPricingTypeLabels,
  FreightVisibilityTypeLabels,
  QuantityUnitOptions,
  VehicleTypeLabels,
  VolumeUnitOptions,
  WeightUnitOptions
} from '@/types/enums'
import { toLocalInput, toUtcIso } from '@/utils/format'

const route = useRoute()
const router = useRouter()

const loading = ref(false)
const saving = ref(false)
const rowVersion = ref<string | null>(null)

const form = reactive({
  freightTitle: '',
  cargoName: '',
  cargoDescription: '',
  cargoType: '',
  weight: null as number | null,
  weightUnit: null as number | null,
  volume: null as number | null,
  volumeUnit: null as number | null,
  quantity: null as number | null,
  quantityUnit: null as number | null,
  originProvinceCode: '',
  originCityCode: '',
  originDistrictCode: '',
  originAddress: '',
  destinationProvinceCode: '',
  destinationCityCode: '',
  destinationDistrictCode: '',
  destinationAddress: '',
  loadingContactName: '',
  loadingContactPhone: '',
  unloadingContactName: '',
  unloadingContactPhone: '',
  loadingTimeType: FreightLoadingTimeType.SpecifiedRange as number,
  loadingStartAt: '',
  loadingEndAt: '',
  requiredVehicleType: null as number | null,
  requiredVehicleLength: null as number | null,
  requiredLoadWeight: null as number | null,
  pricingType: FreightPricingType.Fixed as number,
  expectedPrice: null as number | null,
  currencyCode: 'CNY',
  visibilityType: 1,
  expiresAt: ''
})

const isEdit = computed(() => route.params.freightId !== undefined)
const freightId = computed(() => Number(route.params.freightId))

onMounted(async () => {
  if (!isEdit.value) {
    return
  }
  loading.value = true
  try {
    const detail = await getFreightApi(freightId.value)
    rowVersion.value = detail.rowVersion
    form.freightTitle = detail.freightTitle
    form.cargoName = detail.cargoName
    form.cargoDescription = detail.cargoDescription ?? ''
    form.cargoType = detail.cargoType ?? ''
    form.weight = detail.weight
    form.weightUnit = detail.weightUnit
    form.volume = detail.volume
    form.volumeUnit = detail.volumeUnit
    form.quantity = detail.quantity
    form.quantityUnit = detail.quantityUnit
    form.originProvinceCode = detail.originProvinceCode
    form.originCityCode = detail.originCityCode
    form.originDistrictCode = detail.originDistrictCode ?? ''
    form.originAddress = detail.originAddress ?? ''
    form.destinationProvinceCode = detail.destinationProvinceCode
    form.destinationCityCode = detail.destinationCityCode
    form.destinationDistrictCode = detail.destinationDistrictCode ?? ''
    form.destinationAddress = detail.destinationAddress ?? ''
    form.loadingContactName = detail.loadingContactName ?? ''
    form.loadingContactPhone = detail.loadingContactPhone ?? ''
    form.unloadingContactName = detail.unloadingContactName ?? ''
    form.unloadingContactPhone = detail.unloadingContactPhone ?? ''
    form.loadingTimeType = detail.loadingTimeType
    form.loadingStartAt = toLocalInput(detail.loadingStartAt)
    form.loadingEndAt = toLocalInput(detail.loadingEndAt)
    form.requiredVehicleType = detail.requiredVehicleType
    form.requiredVehicleLength = detail.requiredVehicleLength
    form.requiredLoadWeight = detail.requiredLoadWeight
    form.pricingType = detail.pricingType
    form.expectedPrice = detail.expectedPrice
    form.currencyCode = detail.currencyCode || 'CNY'
    form.visibilityType = detail.visibilityType
    form.expiresAt = toLocalInput(detail.expiresAt)
  } catch {
    // 已统一提示。
  } finally {
    loading.value = false
  }
})

const originCityOptions = computed(
  () => CityOptionsByProvince[form.originProvinceCode] ?? []
)
const destinationCityOptions = computed(
  () => CityOptionsByProvince[form.destinationProvinceCode] ?? []
)

function onOriginProvinceChange(): void {
  if (!originCityOptions.value.some((item) => item.code === form.originCityCode)) {
    form.originCityCode = ''
  }
}

function onDestinationProvinceChange(): void {
  if (!destinationCityOptions.value.some((item) => item.code === form.destinationCityCode)) {
    form.destinationCityCode = ''
  }
}

function onLoadingTimeTypeChange(): void {
  if (form.loadingTimeType !== FreightLoadingTimeType.SpecifiedRange) {
    form.loadingStartAt = ''
    form.loadingEndAt = ''
  }
}

function onPricingTypeChange(): void {
  if (form.pricingType === FreightPricingType.DriverQuotation) {
    form.expectedPrice = null
  }
}

function optionalText(value: string): string | null {
  const trimmed = value.trim()
  return trimmed.length > 0 ? trimmed : null
}

function validate(): string | null {
  if (!form.freightTitle.trim()) {
    return '请输入货源标题'
  }
  if (!form.cargoName.trim()) {
    return '请输入货物名称'
  }
  if (!form.originProvinceCode || !form.originCityCode) {
    return '请选择起点省份与城市'
  }
  if (!form.destinationProvinceCode || !form.destinationCityCode) {
    return '请选择终点省份与城市'
  }

  const pairs: Array<[string, number | null, number | null]> = [
    ['重量', form.weight, form.weightUnit],
    ['体积', form.volume, form.volumeUnit],
    ['数量', form.quantity, form.quantityUnit]
  ]
  for (const [name, value, unit] of pairs) {
    if (value !== null && value !== undefined && unit === null) {
      return `${name}已填写数值，必须同时选择单位`
    }
    if ((value === null || value === undefined) && unit !== null) {
      return `${name}已选择单位，必须同时填写数值`
    }
    if (value !== null && value !== undefined && value <= 0) {
      return `${name}必须大于零`
    }
  }

  if (form.loadingTimeType === FreightLoadingTimeType.SpecifiedRange) {
    if (!form.loadingStartAt || !form.loadingEndAt) {
      return '指定时间段模式下必须填写装货开始时间与结束时间'
    }
    if (new Date(form.loadingEndAt).getTime() < new Date(form.loadingStartAt).getTime()) {
      return '装货结束时间不能早于开始时间'
    }
  }

  if (form.pricingType === FreightPricingType.DriverQuotation) {
    if (form.expectedPrice !== null && form.expectedPrice !== undefined) {
      return '自由报价模式下不能填写预期价格'
    }
  } else {
    if (form.expectedPrice === null || form.expectedPrice === undefined) {
      return '该定价模式下必须填写预期价格'
    }
    if (form.expectedPrice <= 0) {
      return '预期价格必须大于零'
    }
  }
  return null
}

function buildPayload(): Record<string, unknown> {
  const payload: Record<string, unknown> = {
    freightTitle: form.freightTitle.trim(),
    cargoName: form.cargoName.trim(),
    cargoDescription: optionalText(form.cargoDescription),
    cargoType: optionalText(form.cargoType),
    weight: form.weight,
    weightUnit: form.weightUnit,
    volume: form.volume,
    volumeUnit: form.volumeUnit,
    quantity: form.quantity,
    quantityUnit: form.quantityUnit,
    originProvinceCode: form.originProvinceCode.trim(),
    originCityCode: form.originCityCode.trim(),
    originDistrictCode: optionalText(form.originDistrictCode),
    originAddress: optionalText(form.originAddress),
    destinationProvinceCode: form.destinationProvinceCode.trim(),
    destinationCityCode: form.destinationCityCode.trim(),
    destinationDistrictCode: optionalText(form.destinationDistrictCode),
    destinationAddress: optionalText(form.destinationAddress),
    loadingContactName: optionalText(form.loadingContactName),
    loadingContactPhone: optionalText(form.loadingContactPhone),
    unloadingContactName: optionalText(form.unloadingContactName),
    unloadingContactPhone: optionalText(form.unloadingContactPhone),
    loadingTimeType: form.loadingTimeType,
    loadingStartAt: toUtcIso(form.loadingStartAt),
    loadingEndAt: toUtcIso(form.loadingEndAt),
    requiredVehicleType: form.requiredVehicleType,
    requiredVehicleLength: form.requiredVehicleLength,
    requiredLoadWeight: form.requiredLoadWeight,
    pricingType: form.pricingType,
    expectedPrice: form.expectedPrice,
    currencyCode: form.currencyCode.trim() || 'CNY',
    visibilityType: form.visibilityType,
    expiresAt: toUtcIso(form.expiresAt)
  }
  if (isEdit.value) {
    payload.rowVersion = rowVersion.value
  }
  return payload
}

async function handleSubmit(): Promise<void> {
  const error = validate()
  if (error) {
    ElMessage.warning(error)
    return
  }
  saving.value = true
  try {
    if (isEdit.value) {
      await updateFreightApi(freightId.value, buildPayload())
      ElMessage.success('货源已更新')
      await router.push(`/freights/${freightId.value}`)
    } else {
      const newId = await createFreightApi(buildPayload())
      ElMessage.success('货源已创建为草稿')
      await router.push(`/freights/${newId}`)
    }
  } catch {
    // 已统一提示。
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.section-title {
  margin: 20px 0 12px;
  padding-left: 8px;
  border-left: 3px solid var(--cr-primary);
  font-size: 14px;
  font-weight: 600;
}

.pair-field {
  display: flex;
  gap: 8px;
  width: 100%;
}
</style>
